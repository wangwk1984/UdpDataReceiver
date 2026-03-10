using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Channels;

namespace UdpDataReceiver
{
    public partial class Form1 : Form
    {
        private const int UiMaxFrameCount = 3000;
        private const int UiRefreshFrameCount = 50;
        private const int BatchFrameCount = 1000;
        private const long MaxFileSizeBytes = 10 * 1024 * 1024;

        private CancellationTokenSource? _cts;
        private UdpClient? _udpClient;
        private Channel<byte[]>? _rawPacketChannel;
        private Channel<ParsedFrame>? _parsedFrameChannel;
        private List<Task>? _pipelineTasks;
        private List<string> _fileBuffer = new();
        private readonly SemaphoreSlim _fileWriteLock = new(1, 1);
        private string _dataDirectory = string.Empty;
        private string _currentFilePath = string.Empty;
        // private int _fileIndex = 1; // 不再需要索引
        private int _parserRemaining;
        private IPAddress? _allowedSourceIp;
        private long _receivedFrameCount;
        private long _savedFrameCount;
        private readonly List<ParsedFrame> _uiFrameBuffer = new(UiMaxFrameCount);

        public Form1()
        {
            InitializeComponent();
            FormClosing += Form1_FormClosing;
        }

        private async void btnStart_Click(object sender, EventArgs e)
        {
            if (_cts != null)
            {
                return;
            }

            if (!TryGetEndpointSettings(out var localIp, out var localPort, out var sourceIp))
            {
                return;
            }

            try
            {
                _allowedSourceIp = sourceIp;
                _dataDirectory = Path.Combine(AppContext.BaseDirectory, "data");
                Directory.CreateDirectory(_dataDirectory);
                _currentFilePath = BuildFilePath();
                _receivedFrameCount = 0;
                _savedFrameCount = 0;
                SetCounters(_receivedFrameCount, _savedFrameCount);
                _uiFrameBuffer.Clear();
                RefreshFrameChart();

                _rawPacketChannel = Channel.CreateUnbounded<byte[]>(new UnboundedChannelOptions
                {
                    SingleWriter = true,
                    SingleReader = false
                });
                _parsedFrameChannel = Channel.CreateUnbounded<ParsedFrame>(new UnboundedChannelOptions
                {
                    SingleWriter = false,
                    SingleReader = true
                });

                _cts = new CancellationTokenSource();
                _udpClient = new UdpClient(new IPEndPoint(localIp, localPort));

                ToggleControls(running: true);
                SetStatus($"监听中：{localIp}:{localPort}，仅接收 {sourceIp}");

                _parserRemaining = Math.Max(2, Environment.ProcessorCount / 2);
                _pipelineTasks = new List<Task>(_parserRemaining + 2)
                {
                    Task.Run(() => ReceiveLoopAsync(_cts.Token))
                };

                for (var i = 0; i < _parserRemaining; i++)
                {
                    _pipelineTasks.Add(Task.Run(() => ParseLoopAsync(_cts.Token)));
                }

                _pipelineTasks.Add(Task.Run(() => ConsumeLoopAsync(_cts.Token)));
            }
            catch
            {
                await StopPipelineAsync();
                MessageBox.Show("启动失败，请检查IP/端口是否被占用。", "错误", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void btnStop_Click(object sender, EventArgs e)
        {
            await StopPipelineAsync();
        }

        private async void Form1_FormClosing(object? sender, FormClosingEventArgs e)
        {
            await StopPipelineAsync();
        }

        private bool TryGetEndpointSettings(out IPAddress localIp, out int localPort, out IPAddress sourceIp)
        {
            localIp = IPAddress.None;
            localPort = 0;
            sourceIp = IPAddress.None;

            if (!IPAddress.TryParse(txtLocalIp.Text.Trim(), out localIp))
            {
                MessageBox.Show("本机IP格式错误。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            if (!int.TryParse(txtLocalPort.Text.Trim(), out localPort) || localPort <= 0 || localPort > 65535)
            {
                MessageBox.Show("本机端口范围应为1-65535。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            if (!IPAddress.TryParse(txtSourceIp.Text.Trim(), out sourceIp))
            {
                MessageBox.Show("数据源IP格式错误。", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            return true;
        }

        private async Task ReceiveLoopAsync(CancellationToken cancellationToken)
        {
            if (_udpClient == null || _rawPacketChannel == null)
            {
                return;
            }

            try
            {
                while (!cancellationToken.IsCancellationRequested)
                {
                    UdpReceiveResult result;
                    try
                    {
                        result = await _udpClient.ReceiveAsync(cancellationToken);
                    }
                    catch
                    {
                        continue;
                    }

                    if (_allowedSourceIp != null && !result.RemoteEndPoint.Address.Equals(_allowedSourceIp))
                    {
                        continue;
                    }

                    var receivedCount = Interlocked.Increment(ref _receivedFrameCount);
                    SetCounters(receivedCount, Interlocked.Read(ref _savedFrameCount));

                    try
                    {
                        await _rawPacketChannel.Writer.WriteAsync(result.Buffer, cancellationToken);
                    }
                    catch
                    {
                        break;
                    }
                }
            }
            finally
            {
                _rawPacketChannel.Writer.TryComplete();
            }
        }

        private async Task ParseLoopAsync(CancellationToken cancellationToken)
        {
            if (_rawPacketChannel == null || _parsedFrameChannel == null)
            {
                return;
            }

            int? lastFrameLength = null;
            int? lastHeaderIndex = null;
            try
            {
                await foreach (var packet in _rawPacketChannel.Reader.ReadAllAsync(cancellationToken))
                {
                    if (ExtractValidFrame(packet, lastFrameLength, lastHeaderIndex, out var payload, out var frameLen, out var headerIdx))
                    {
                        lastFrameLength = frameLen;
                        lastHeaderIndex = headerIdx;
                        try
                        {
                            await _parsedFrameChannel.Writer.WriteAsync(
                                new ParsedFrame(DateTime.Now, payload.Elevation1, payload.Elevation2, payload.Mileage),
                                cancellationToken);
                        }
                        catch
                        {
                            break;
                        }
                    }
                }
            }
            catch
            {
            }
            finally
            {
                if (Interlocked.Decrement(ref _parserRemaining) == 0)
                {
                    _parsedFrameChannel.Writer.TryComplete();
                }
            }
        }

        private async Task ConsumeLoopAsync(CancellationToken cancellationToken)
        {
            if (_parsedFrameChannel == null)
            {
                return;
            }

            var pendingUiFrames = new List<ParsedFrame>(UiRefreshFrameCount);

            try
            {
                await foreach (var frame in _parsedFrameChannel.Reader.ReadAllAsync(cancellationToken))
                {
                    var line = $"{frame.Timestamp:HH:mm:ss.fff},{frame.Elevation1},{frame.Elevation2},{(int)frame.Mileage}"; // 确保里程显示为整数
                    pendingUiFrames.Add(frame);
                    if (pendingUiFrames.Count >= UiRefreshFrameCount)
                    {
                        AppendFramesToUi(pendingUiFrames);
                        pendingUiFrames = new List<ParsedFrame>(UiRefreshFrameCount);
                    }

                    _fileBuffer.Add(line);

                    if (_fileBuffer.Count >= BatchFrameCount)
                    {
                        await FlushBufferToFileAsync(cancellationToken);
                    }
                }

                if (pendingUiFrames.Count > 0)
                {
                    AppendFramesToUi(pendingUiFrames);
                }
            }
            catch
            {
            }
        }

        // 新增：多帧头容错解析
        private static bool ExtractValidFrame(byte[] packet, int? lastFrameLength, int? lastHeaderIndex, out ParsedPayload payload, out int frameLength, out int headerIndex)
        {
            payload = default;
            frameLength = 10; // 固定帧长
            headerIndex = -1;
            if (packet.Length < frameLength)
                return false;

            // 记录所有帧头
            var headerList = new List<int>();
            for (int i = 4; i <= packet.Length - 6; i++)
            {
                if (packet[i] == 0xAA && packet[i + 1] == 0x55)
                {
                    headerList.Add(i);
                }
            }

            // 优先用与前一帧一致的帧头和长度
            int? useHeader = null;
            if (lastHeaderIndex.HasValue)
            {
                foreach (var idx in headerList)
                {
                    if (idx == lastHeaderIndex.Value && packet.Length >= frameLength)
                    {
                        useHeader = idx;
                        break;
                    }
                }
            }
            // 否则用第一个合法帧头
            if (!useHeader.HasValue && headerList.Count > 0)
            {
                foreach (var idx in headerList)
                {
                    if (idx >= 4 && idx + 5 < packet.Length)
                    {
                        useHeader = idx;
                        break;
                    }
                }
            }
            if (!useHeader.HasValue)
                return false;

            int iHeader = useHeader.Value;
            // 检查帧长一致性
            if (lastFrameLength.HasValue && packet.Length != lastFrameLength.Value)
                return false;

            // 提取数据并做新公式转换
            try
            {
                var byte1 = packet[iHeader - 4];
                var byte2 = packet[iHeader - 3];
                var byte3 = packet[iHeader - 2];
                var byte4 = packet[iHeader - 1];
                var byte5 = packet[iHeader + 2];
                var byte6 = packet[iHeader + 3];
                var byte7 = packet[iHeader + 4];
                var byte8 = packet[iHeader + 5];

                var elevation1Raw = byte2 * 256 + byte1;
                var elevation2Raw = byte4 * 256 + byte3;
                var mileageRaw = (uint)(byte5 + byte6 * 256 + byte7 * 256 * 256 + byte8 * 256 * 256 * 256);

                // 新公式
                var elevation1 = Math.Round(elevation1Raw / 1000.0 * 125 - 500, 1);
                var elevation2 = Math.Round(elevation2Raw / 1000.0 * 125 - 500, 1);
                var mileage = mileageRaw; // 修改为直接等于 mileageRaw
                payload = new ParsedPayload(elevation1, elevation2, mileage);
                headerIndex = iHeader;
                frameLength = packet.Length;
                return true;
            }
            catch
            {
                return false;
            }
        }

        private void AppendFramesToUi(List<ParsedFrame> frames)
        {
            if (IsDisposed || frames.Count == 0)
            {
                return;
            }

            BeginInvoke(new Action(() =>
            {
                _uiFrameBuffer.AddRange(frames);
                if (_uiFrameBuffer.Count > UiMaxFrameCount)
                {
                    _uiFrameBuffer.RemoveRange(0, _uiFrameBuffer.Count - UiMaxFrameCount);
                }

                RefreshFrameChart();
            }));
        }

        private void RefreshFrameChart()
        {
            if (chartFrames.Width <= 0 || chartFrames.Height <= 0)
            {
                return;
            }

            var bitmap = new Bitmap(chartFrames.Width, chartFrames.Height);
            using var g = Graphics.FromImage(bitmap);
            g.Clear(Color.White);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            const float left = 70;
            const float right = 20;
            const float top = 20;
            const float bottom = 50;

            var plotWidth = bitmap.Width - left - right;
            var plotHeight = bitmap.Height - top - bottom;
            if (plotWidth <= 0 || plotHeight <= 0)
            {
                return;
            }

            using var axisPen = new Pen(Color.Black, 1);
            g.DrawLine(axisPen, left, top, left, top + plotHeight);
            g.DrawLine(axisPen, left, top + plotHeight, left + plotWidth, top + plotHeight);

            using var labelBrush = new SolidBrush(Color.Black);
            using var labelFont = new Font("Microsoft YaHei", 9F);
            g.DrawString("数据序号", labelFont, labelBrush, left + plotWidth - 150, top + plotHeight + 20); // 向左调整100像素
            g.DrawString("高程", labelFont, labelBrush, 15, top - 2);

            if (_uiFrameBuffer.Count > 0)
            {
                var visibleDataCount = (int)(plotWidth * 2); // 每像素显示2个数据
                var startIndex = Math.Max(0, _uiFrameBuffer.Count - visibleDataCount);
                var visibleFrames = _uiFrameBuffer.Skip(startIndex).ToList();

                var minElevation = visibleFrames.Min(f => Math.Min(f.Elevation1, f.Elevation2));
                var maxElevation = visibleFrames.Max(f => Math.Max(f.Elevation1, f.Elevation2));
                var range = (maxElevation - minElevation) * 1.2;
                minElevation -= range * 0.1;
                maxElevation += range * 0.1;

                // 调整起点为100的倍数
                var yStart = Math.Floor(minElevation / 100) * 100;
                var yEnd = Math.Ceiling(maxElevation / 100) * 100;
                var yInterval = 100;

                // 绘制纵轴刻度和标识
                for (var yValue = yStart; yValue <= yEnd; yValue += yInterval)
                {
                    var y = (float)(top + plotHeight - (yValue - minElevation) / (maxElevation - minElevation) * plotHeight);
                    g.DrawLine(axisPen, left - 5, y, left, y);
                    g.DrawString(yValue.ToString("F0"), labelFont, labelBrush, left - 40, y - 8);
                }

                PointF MapPoint(ParsedFrame frame, int index, bool elevation1)
                {
                    var x = (float)((index - startIndex) / (double)(visibleDataCount - 1) * plotWidth + left);
                    var yValue = elevation1 ? frame.Elevation1 : frame.Elevation2;
                    var y = (float)(top + plotHeight - (yValue - minElevation) / (maxElevation - minElevation) * plotHeight);
                    return new PointF(x, y);
                }

                using var penElevation1 = new Pen(Color.RoyalBlue, 1.6f);
                using var penElevation2 = new Pen(Color.OrangeRed, 1.6f);
                var points1 = visibleFrames.Select((frame, index) => MapPoint(frame, startIndex + index, true)).ToArray();
                var points2 = visibleFrames.Select((frame, index) => MapPoint(frame, startIndex + index, false)).ToArray();

                if (points1.Length > 1)
                {
                    g.DrawLines(penElevation1, points1);
                    g.DrawLines(penElevation2, points2);
                }

                g.DrawString($"数据点: {startIndex + 1} - {_uiFrameBuffer.Count}", labelFont, labelBrush, left + 4, top + plotHeight + 20);
                g.DrawString($"高程: {minElevation:F1} - {maxElevation:F1}", labelFont, labelBrush, left + 230, top + plotHeight + 20);

                // 更新最新一帧的高程值和里程显示
                var latestFrame = _uiFrameBuffer.Last();
                lblElevation1.Text = $"高程1: {latestFrame.Elevation1:F1}";
                lblElevation2.Text = $"高程2: {latestFrame.Elevation2:F1}";
                lblMileage.Text = $"里程: {latestFrame.Mileage:F3}";
            }

            using var legendPen1 = new Pen(Color.RoyalBlue, 2f);
            using var legendPen2 = new Pen(Color.OrangeRed, 2f);
            g.DrawLine(legendPen1, bitmap.Width - 220, 18, bitmap.Width - 190, 18);
            g.DrawString("高程1", labelFont, labelBrush, bitmap.Width - 185, 8);
            g.DrawLine(legendPen2, bitmap.Width - 140, 18, bitmap.Width - 110, 18);
            g.DrawString("高程2", labelFont, labelBrush, bitmap.Width - 105, 8);

            var previousImage = chartFrames.Image;
            chartFrames.Image = bitmap;
            previousImage?.Dispose();
        }

        private async Task FlushBufferToFileAsync(CancellationToken cancellationToken)
        {
            if (_fileBuffer.Count == 0)
            {
                return;
            }

            await _fileWriteLock.WaitAsync(cancellationToken);
            try
            {
                if (string.IsNullOrWhiteSpace(_currentFilePath))
                {
                    _currentFilePath = BuildFilePath();
                }

                if (File.Exists(_currentFilePath))
                {
                    var fileInfo = new FileInfo(_currentFilePath);
                    if (fileInfo.Length >= MaxFileSizeBytes)
                    {
                        _currentFilePath = BuildFilePath();
                    }
                }

                var savedNow = _fileBuffer.Count;
                var content = string.Join(Environment.NewLine, _fileBuffer) + Environment.NewLine;
                await File.AppendAllTextAsync(_currentFilePath, content, Encoding.UTF8, cancellationToken);
                _fileBuffer.Clear();

                var savedTotal = Interlocked.Add(ref _savedFrameCount, savedNow);
                SetCounters(Interlocked.Read(ref _receivedFrameCount), savedTotal);
            }
            finally
            {
                _fileWriteLock.Release();
            }
        }

        private string BuildFilePath()
        {
            return Path.Combine(_dataDirectory, $"udp_frames_{DateTime.Now:yyyyMMdd_HHmmss}.txt");
        }

        private async Task StopPipelineAsync()
        {
            var cts = _cts;
            if (cts == null)
            {
                return;
            }

            _cts = null;

            try
            {
                cts.Cancel();
                _udpClient?.Dispose();

                if (_pipelineTasks != null && _pipelineTasks.Count > 0)
                {
                    await Task.WhenAll(_pipelineTasks);
                }
            }
            catch
            {
            }
            finally
            {
                cts.Dispose();
                _udpClient = null;
                _rawPacketChannel = null;
                _parsedFrameChannel = null;
                _pipelineTasks = null;
            }

            try
            {
                await FlushBufferToFileAsync(CancellationToken.None);
            }
            catch
            {
            }

            ToggleControls(running: false);
            SetStatus("已停止");
        }

        private void ToggleControls(bool running)
        {
            txtLocalIp.Enabled = !running;
            txtLocalPort.Enabled = !running;
            txtSourceIp.Enabled = !running;
            btnStart.Enabled = !running;
            btnStop.Enabled = running;
        }

        private void SetStatus(string text)
        {
            if (IsDisposed)
            {
                return;
            }

            BeginInvoke(new Action(() => lblStatus.Text = text));
        }

        private void SetCounters(long received, long saved)
        {
            if (IsDisposed)
            {
                return;
            }

            BeginInvoke(new Action(() => lblCounters.Text = $"已接收总帧数: {received} / 已保存总帧数: {saved}"));
        }

        private void btnClear_Click(object sender, EventArgs e)
        {
            _uiFrameBuffer.Clear();
            RefreshFrameChart();
        }

        private readonly record struct ParsedPayload(double Elevation1, double Elevation2, double Mileage);

        private readonly record struct ParsedFrame(DateTime Timestamp, double Elevation1, double Elevation2, double Mileage);
    }
}
