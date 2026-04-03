using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MappingControl;
using MyConfig;
using MyTcpHelper.Models;
using OptiView.Communication.Models;
using OptiView.Communication.Services;
using PropertyChanged;
using System.Diagnostics;
using System.Net.Sockets;
using System.Threading;
using System.Windows.Controls;
using System.Windows.Shapes;

namespace BoardCardControl
{

    [AddINotifyPropertyChangedInterface]
    internal class MainWindowViewModel
    {
        public UnitData MyUnitData
        {
            get;
            set;
        } = new UnitData();

        public MyBoardCard MyBoardCard_
        {
            get;
            set;
        }
        public bool IsDbConnected { get; set; } = false;
        public bool IsCameraA0UpConnected { get; set; } = false;
        public bool IsCameraA0DnConnected { get; set; } = false;
        public bool IsCameraB0UpConnected { get; set; } = false;
        public bool IsCameraB0DnConnected { get; set; } = false;


        public bool IsBoardCard8008Connected { get; set; } = false;
        public bool IsBoardCard8007Connected { get; set; } = false;
        public bool IsPLCConnected { get; set; } = false;

        public bool IsConnected(TcpClient client)
        {
            try
            {
                if (client != null && client.Client != null && client.Client.Connected)
                {
                    /* 如果 Poll 返回 true 且 Available 为 0，说明连接已关闭 */
                    if (client.Client.Poll(0, SelectMode.SelectRead))
                    {
                        byte[] buff = new byte[1];
                        if (client.Client.Receive(buff, SocketFlags.Peek) == 0)
                        {
                            return false;
                        }
                    }
                    return true;
                }
                else
                {
                    return false;
                }
            }
            catch
            {
                return false;
            }
        }
        public MainWindowViewModel()
        {
            connectMission();
        }
        public void connectMission()
        {
            _ = Task.Run(async () =>
            {

                while (true)
                {
                    try
                    {
                        if (MyBoardCard_ == null)
                            continue;
                        IsDbConnected = MyBoardCard_.db.IsSpecificDeviceOnline;
                        IsCameraA0UpConnected = MyBoardCard_.activatePositioningCameraViewModelA0Up.IsSpecificDeviceOnline;
                        IsCameraA0DnConnected = MyBoardCard_.activatePositioningCameraViewModelA0Dn.IsSpecificDeviceOnline;
                        IsCameraB0UpConnected = MyBoardCard_.activatePositioningCameraViewModelB0Up.IsSpecificDeviceOnline;
                        IsCameraB0DnConnected = MyBoardCard_.activatePositioningCameraViewModelB0Dn.IsSpecificDeviceOnline;

                        IsBoardCard8008Connected = IsConnected(MyBoardCard_._tcpModel.clientA.Client);
                        IsPLCConnected = IsConnected(MyBoardCard_._tcpModel.clientB.Client);
                        IsBoardCard8007Connected = IsConnected(MyBoardCard_._tcpModel.clientC.Client);
                    }
                    catch (Exception e)
                    {

                    }
                    await Task.Delay(200);

                }

            });
        }

    }

}
namespace BoardCardControl
{
    public partial class MyBoardCard : BoardCard
    {


        #region 需要重写
        //public override bool GetLeagleData(out string productCode)
        //{
        //    productCode = $"{DateTime.Now},_{DateTime.Now}"; // 示例实现，返回一个时间产品代码
        //    return true; // 示例实现，假设数据总是合法的
        //}
        public override bool GetLeagleData(out string productCode)
        {

            bool isTest = _configHelper.GetValue("isDbTest") == "1";
            productCode = string.Empty;

            if (isTest)
            {
                productCode = $"{DateTime.Now},_{DateTime.Now}"; // 示例实现，返回一个时间产品代码
                return true; // 示例实现，假设数据总是合法的
            }

            // 1. 获取对应的 ViewModel 实例
            // 【注意】：这里假设你类中有一个专门用于 Leagle/扫码枪 的 ViewModel 成员变量
            // 如果是复用 A0Up 相机，请改为: var vm = activatePositioningCameraViewModelA0Up;
            var vm = db;

            // 2. 基础校验
            if (vm == null) return false;

            if (!vm.IsConnected)
            {
                vm.AppendLog($"[错误] Leagle 设备未连接");
                return false;
            }

            // 3. 执行同步等待逻辑
            string receivedDataStr = string.Empty; // 用于在回调中临时存储数据

            using (AutoResetEvent waitHandle = new AutoResetEvent(false))
            {
                // 定义回调
                Action<ClientData> handler = (data) =>
                {
                    receivedDataStr = data.Value; // 获取设备回复的内容
                    waitHandle.Set();             // 收到消息，释放锁
                };

                try
                {
                    vm.OnMessageReceived += handler; // 订阅事件

                    // 设置发送命令
                    vm.ActionText = "RequestData"; // 根据需求修改为 RequestData
                    vm.ValueText = "120";            // 填充默认值，避免空值校验拦截

                    // 发送指令
                    vm.Send();

                    // 等待回复 (根据设备响应速度调整，这里设为 2000ms)
                    if (!waitHandle.WaitOne(int.Parse(_configHelper.GetValue("dbTimeout"))))
                    {
                        vm.AppendLog($"[超时] Leagle 设备在发送 RequestData 后超过{_configHelper.GetValue("dbTimeout")}秒未回复");
                        return false;
                    }
                }
                catch (Exception ex)
                {
                    vm.AppendLog($"[异常] 发送或接收数据出错: {ex.Message}");
                    return false;
                }
                finally
                {
                    vm.OnMessageReceived -= handler; // 确保移除事件订阅，防止内存泄漏
                }
            }

            // 4. 处理结果
            if (!string.IsNullOrEmpty(receivedDataStr))
            {
                productCode = receivedDataStr;
                vm.AppendLog($"[成功] 获取到 Leagle 数据: {productCode}");
                //记录一条log
                MyLogAService.Info($"接收数据库信息：{productCode}");

                //vm.AppendLog($"{DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff")}[成功] 获取到 Leagle 数据: {productCode}");

                return true;
            }

            return false;
        }
        //public override bool ActivatePositioningCamera(PositioningCameraCode positioningCameraCode, out PositionResult result, string fileName)
        //{
        //    result = new PositionResult
        //    {
        //        FData = new double[] { -16.8414, -5.94498, 0.0 },
        //        ZData = new double[] { 4.0, 5.0, 6.0 }
        //    };
        //    Thread.Sleep(int.Parse(_configHelper.GetValue("ActivatePositioningCameraDelayTime")));


        //    return true;
        //}
        public override bool ActivatePositioningCamera(PositioningCameraCode positioningCameraCode, out PositionResult result, string fileName)
        {
            try
            {


                result = null;

                // 1. 根据枚举选择对应的 ViewModel 实例
                ActivatePositioningCameraViewModel vm = null;
                string testSTring = string.Empty;

                // 1. 增加高精度计时器
                Stopwatch sw = Stopwatch.StartNew();

                var isTEST = _configHelper.GetValue("isTEST");
                switch (positioningCameraCode)
                {
                    case PositioningCameraCode.A0Up:
                        vm = activatePositioningCameraViewModelA0Up;
                        testSTring = "10,10,10,10,10,10";
                        break;
                    case PositioningCameraCode.A0Dn:
                        vm = activatePositioningCameraViewModelA0Dn;
                        testSTring = "20,20,20,20,20,20";
                        break;
                    case PositioningCameraCode.B0Up:
                        vm = activatePositioningCameraViewModelB0Up;
                        testSTring = "30,30,30,30,30,30";
                        break;
                    case PositioningCameraCode.B0Dn:
                        vm = activatePositioningCameraViewModelB0Dn;
                        testSTring = "40,40,40,40,40,40";
                        break;
                    default:
                        return false; // 未知的枚举类型
                }

                // 2. 校验 ViewModel 是否存在以及是否连接
                if (vm == null) return false;

                if (!vm.IsConnected)
                {
                    vm.AppendLog($"[错误] 相机 {positioningCameraCode} 未连接");
                    return false;
                }

                // 3. 执行通用的同步等待逻辑 (所有相机共用这一套代码)
                string receivedDataStr = string.Empty;

                using (AutoResetEvent waitHandle = new AutoResetEvent(false))
                {
                    // 定义回调
                    Action<ClientData> handler = (data) =>
                    {
                        Console.WriteLine("");
                        Console.WriteLine("");
                        Console.WriteLine("");
                        Console.WriteLine("");

                        Console.WriteLine(data.Action);
                        // 仅当收到预期回复时才放行
                        if (data.Action.Contains("SHOT") || data.Action == "Result")
                        {
                            receivedDataStr = data.Value;
                            waitHandle.Set();
                        }
                    };

                    try
                    {
                        vm.OnMessageReceived += handler; // 订阅事件

                        vm.ActionText = "SHOT";
                        vm.ValueText = string.IsNullOrWhiteSpace(fileName) ? "0" : fileName;

                        if (isTEST == "1")
                        {
                            vm.ActionText = "SHOT_TEST";
                            vm.ValueText = testSTring; // 避免空值校验拦截
                        }
                        MyLogAService.Info($"[发送] 准备触发相机 {positioningCameraCode}, 相片名:{vm.ValueText}");
                        vm.Send();

                        // 等待 2000ms
                        if (!waitHandle.WaitOne(10000))
                        {
                            MyLogAService.Info($"[超时] 相机 {positioningCameraCode} 超过10秒未回复");
                            return false;
                        }
                    }
                    finally
                    {
                        vm.OnMessageReceived -= handler; // 移除事件订阅
                    }
                }

                // 4. 解析结果
                if (!string.IsNullOrEmpty(receivedDataStr))
                {
                    try
                    {
                        var parts = receivedDataStr.Split(',');
                        if (parts.Length >= 6)
                        {
                            double[] vals = parts.Select(double.Parse).ToArray();
                            result = new PositionResult
                            {
                                ZData = new double[] { vals[0], vals[1], vals[2] },
                                FData = new double[] { vals[3], vals[4], vals[5] }
                            };
                            vm.AppendLog($"[成功] 相机 {positioningCameraCode} 获取坐标: {receivedDataStr}, 相片名:{fileName}, 通信+处理总耗时: {sw.ElapsedMilliseconds}ms");
                            MyLogAService.Info($"[成功] 相机 {positioningCameraCode} 获取坐标: {receivedDataStr}, 相片名:{fileName}, 通信+处理总耗时: {sw.ElapsedMilliseconds}ms");
                            return true;
                        }
                    }
                    catch (Exception ex)
                    {
                        vm.AppendLog($"[异常] 数据解析失败: {ex.Message}");
                    }
                }

                return false;
            }
            catch (Exception e)
            {
                result = null;
                return false;
            }
        }


        public override bool InferIsOK(InspectionCameraCode inspectionCameraCode, out string productCode)
        {
            productCode = string.Empty; // 必须首先赋初值

            try
            {
                // 1. 测试模式处理
                var isTEST = _configHelper.GetValue("isTEST");
                if (isTEST == "1")
                {
                    Thread.Sleep(int.Parse(_configHelper.GetValue("InspectCameraDelayTime")));
                    // 测试模式下，模拟输出上下的二维码
                    productCode = $"UP_TEST_{DateTime.Now:HHmmss},DN_TEST_{DateTime.Now:HHmmss}";
                    return true;
                }

                // 2. 根据枚举选择对应的 ViewModel 通信实例
                ActivatePositioningCameraViewModel vm = null;
                switch (inspectionCameraCode)
                {
                    case InspectionCameraCode.A0:
                        vm = InspectionCameraViewModelA; // A线的检测通信口
                        break;
                    case InspectionCameraCode.B0:
                        vm = InspectionCameraViewModelB; // B线的检测通信口 
                        break;
                    default:
                        return false;
                }

                // 3. 校验通信口状态
                if (vm == null) return false;

                if (!vm.IsConnected)
                {
                    vm.AppendLog($"[错误] 检测相机 {inspectionCameraCode} 未连接");
                    return false;
                }

                // 4. 执行同步等待发送与接收
                string receivedDataStr = string.Empty;
                using (AutoResetEvent waitHandle = new AutoResetEvent(false))
                {
                    // 定义回调
                    Action<ClientData> handler = (data) =>
                    {
                        receivedDataStr = data.Value;
                        waitHandle.Set();
                    };

                    try
                    {
                        vm.OnMessageReceived += handler; // 订阅事件

                        // 发送检测指令
                        vm.ActionText = "SHOT";
                        vm.ValueText = "0"; // 避免空值校验拦截
                        vm.Send();

                        // 等待 10000ms
                        if (!waitHandle.WaitOne(10000))
                        {
                            vm.AppendLog($"[超时] 检测相机 {inspectionCameraCode} 超过10秒未回复");
                            return false;
                        }
                    }
                    finally
                    {
                        vm.OnMessageReceived -= handler; // 确保移除订阅，防止内存泄漏或多次触发
                    }
                }

                // 5. 解析结果
                if (!string.IsNullOrEmpty(receivedDataStr))
                {
                    try
                    {
                        // 预期格式: isNG(bool), 上二维码, 下二维码, 上文字码, 下文字码, 上保留码, 下保留码
                        var parts = receivedDataStr.Split(',');

                        // 6个逗号，切割后长度必定是 7
                        if (parts.Length >= 7)
                        {
                            string isNGStr = parts[0].Trim().ToLower(); // "true" 或 "false"
                            string upQR = parts[1];
                            string downQR = parts[2];
                            string upText = parts[3];
                            string downText = parts[4];
                            string upReserve = parts[5];
                            string downReserve = parts[6];

                            // 按照原格式拼接除了 isNGStr 之外的所有码
                            // 格式：上二维码,下二维码,上文字码,下文字码,上保留码,下保留码
                            productCode = $"{upQR},{downQR},{upText},{downText},{upReserve},{downReserve}";

                            vm.AppendLog($"[成功] 检测相机返回数据: {receivedDataStr}，解析产品码为: {productCode}");

                            // 逻辑判断：isNG 为 "false" 说明没有不良，返回 true (OK)
                            if (isNGStr == "false")
                            {
                                return true;
                            }
                            else // "true" 代表是不良品 (NG)
                            {
                                return false;
                            }
                        }
                        else
                        {
                            vm.AppendLog($"[异常] 返回数据格式不正确，预期7段数据，实际为{parts.Length}段: {receivedDataStr}");
                        }
                    }
                    catch (Exception ex)
                    {
                        vm.AppendLog($"[异常] 检测数据解析失败: {ex.Message}");
                    }
                }

                return false;
            }
            catch (Exception e)
            {
                productCode = string.Empty;
                // 建议在外部加个统一日志，这里可以 catch 到底层抛出的任何异常
                return false;
            }
        }


        public override bool IsOKData(string productCode)
        {
            try
            {
                // 1. 测试模式处理
                bool isTest = _configHelper.GetValue("isDbTest") == "1";
                if (isTest)
                {
                    MyLogAService.Info($"[测试模式] 模拟校验产品码: {productCode}，默认返回 True");
                    return true;
                }

                // 2. 获取对应的 ViewModel 实例
                var vm = db;

                // 3. 基础校验
                if (vm == null) return false;

                if (!vm.IsConnected)
                {
                    vm.AppendLog($"[错误] 校验数据时，数据库/Leagle 设备未连接");
                    return false;
                }

                if (string.IsNullOrEmpty(productCode))
                {
                    vm.AppendLog($"[错误] 传入校验的 productCode 为空");
                    return false;
                }

                // 4. 执行同步等待逻辑
                string receivedDataStr = string.Empty;

                using (AutoResetEvent waitHandle = new AutoResetEvent(false))
                {
                    Action<ClientData> handler = (data) =>
                    {
                        receivedDataStr = data.Value;
                        waitHandle.Set();
                    };

                    try
                    {
                        vm.OnMessageReceived += handler;

                        // 【需根据实际协议修改 1】: 设置请求校验的指令名称
                        vm.ActionText = "Verify"; // 例如："CheckData"、"Verify"、"IsOK" 等

                        // 将要校验的条码作为内容发送
                        vm.ValueText = productCode;

                        // 发送指令
                        vm.Send();

                        int timeout = int.Parse(_configHelper.GetValue("dbTimeout"));
                        // 等待回复
                        if (!waitHandle.WaitOne(timeout))
                        {
                            vm.AppendLog($"[超时] 数据库在发送 {vm.ActionText} 后超过 {timeout} 毫秒未回复");
                            return false;
                        }
                    }
                    catch (Exception ex)
                    {
                        vm.AppendLog($"[异常] 校验数据发送或接收出错: {ex.Message}");
                        return false;
                    }
                    finally
                    {
                        vm.OnMessageReceived -= handler;
                    }
                }

                // 5. 处理结果
                if (!string.IsNullOrEmpty(receivedDataStr))
                {
                    MyLogAService.Info($"接收数据库校验结果：{receivedDataStr} (校验码: {productCode})");
                    vm.AppendLog($"[成功] 获取到数据校验结果: {receivedDataStr}");

                    // 【需根据实际协议修改 2】: 判断数据库回复什么字符串代表 OK
                    // 这里假设数据库回复 "OK" 或者 "True" 代表合法，不区分大小写
                    string resultStr = receivedDataStr.Trim().ToUpper();
                    if (resultStr == "OK" || resultStr == "TRUE")
                    {
                        return true;
                    }
                    else
                    {
                        vm.AppendLog($"[提示] 数据库判定产品码 {productCode} 不合法 (返回: {receivedDataStr})");
                        return false;
                    }
                }

                return false;
            }
            catch (Exception ex)
            {
                MyLogAService.Info($"校验数据发生严重异常: {ex.Message}");
                return false;
            }
        }
        public override string PreGetPicName(string UpOrDn)
        {
            return $"{UpOrDn}{DateTime.Now}";
        }
        #endregion
    }
    public partial class ActivatePositioningCameraViewModel : ObservableObject
    {
        public ActivatePositioningCameraViewModel(string ip, string port)
        {
            _serverIp = ip;
            _serverPort = port;
            Connect();
        }

        // 1. 【新增】定义公开事件，供外部订阅数据
        public event Action<ClientData>? OnMessageReceived;
        public TcpJsonCommunicator? _comm;

        private Stopwatch? _sw;     // 高精度计时器

        // 可观察属性（source generator 自动实现 INotifyPropertyChanged）
        [ObservableProperty] private string _serverIp = "127.0.0.1";
        [ObservableProperty] private string _serverPort = "5552";
        [ObservableProperty] private string _logText = string.Empty;
        [ObservableProperty] private string _sendContent = string.Empty;
        [ObservableProperty] private bool _isConnected = false;
        [ObservableProperty] private bool _isControlEnabled = true;
        [ObservableProperty] private string _connectButtonText = "连接";
        [ObservableProperty] private string _actionText = "Zoom";   // 默认值，可改
        [ObservableProperty] private string _valueText = "120";    // 默认值，可改
                                                                   // 监控的特定目标
        private const string TargetIp = "127.0.0.1";
        private const string TargetPort = "8888";

        private void OnConnected(object s, string ep)
        {
            AppendLog($"已连接到服务器: {ep}");
            // 核心修改：判断连接对象是否是目标
            UpdateTargetDeviceStatus(ep, true);
        }

        private void OnDisconnected(object s, string reason)
        {
            AppendLog($"连接断开: {reason}");
            MyBoardCard.MyLogAService.Info($"OnDisconnected触发，连接断开: {reason}");
            App.Current.Dispatcher.Invoke(() => IsSpecificDeviceOnline = false);
        }

        // 绑定到bool属性
        [ObservableProperty]
        private bool _isSpecificDeviceOnline;


        private void Connect()
        {
            if (!IsConnected)
            {
                try
                {
                    _comm = new TcpJsonCommunicator(ServerIp, int.Parse(ServerPort), isServer: false);

                    _comm.DataReceived += OnDataReceived;
                    _comm.ConnectionLost += OnConnectionLost;
                    _comm.Connected += OnConnected;
                    _comm.Disconnected += OnDisconnected;

                    ConnectButtonText = "断开";
                    IsConnected = true;
                    AppendLog("[系统] 已启动/连接");
                }
                catch (Exception ex)
                {
                    AppendLog($"[错误] 连接失败：{ex.Message}");
                    ConnectButtonText = "连接";
                }
            }
            else
            {
                // 断开逻辑
                if (_comm != null)
                {
                    _comm.DataReceived -= OnDataReceived;
                    _comm.ConnectionLost -= OnConnectionLost;
                    _comm.Connected -= OnConnected;
                    _comm.Disconnected -= OnDisconnected;
                    _comm.Close();
                }

                ConnectButtonText = "连接";
                IsConnected = false;

                // 手动断开时，灯肯定要灭
                IsSpecificDeviceOnline = false;
                AppendLog("[系统] 已断开");
            }
        }


        public void Send()
        {
            if (!_isConnected)
            {
                AppendLog("[系统] 未连接");
                return; // 建议加上 return
            }

            // 注意：如果发送 SHOT 不需要参数，这里原来的校验会导致发送失败
            // 建议改为：如果不为空才校验，或者在调用前给 ValueText 设置一个占位符
            if (string.IsNullOrWhiteSpace(ActionText)) return;

            // 为了通过校验，如果 ValueText 为空，赋予一个默认值
            if (string.IsNullOrWhiteSpace(ValueText)) ValueText = "0";

            var data = new ClientData
            {
                Action = ActionText.Trim(),
                Value = ValueText.Trim()
            };

            _comm!.SendObject(data);
            AppendLog($"[发送] {data.Action} = {data.Value}");

            if (data.Action.Equals("Speedtest", StringComparison.OrdinalIgnoreCase))
            {
                _sw = Stopwatch.StartNew();
            }
        }

        private void UpdateTargetDeviceStatus(string remoteEndPoint, bool isOnline)
        {
            if (string.IsNullOrEmpty(remoteEndPoint))
            {
                return;
            }

            //if (remoteEndPoint.Contains(TargetIp) && remoteEndPoint.EndsWith(TargetPort))
            //{
                App.Current.Dispatcher.Invoke(() =>
                {
                    IsSpecificDeviceOnline = isOnline;
                });
            //}
        }

        [RelayCommand]
        private void Clear() => LogText = string.Empty;

        // 事件回调
        private void OnDataReceived(ClientData data)
        {
            AppendLog($"[收到] {data.Action} = {data.Value}");

            // 测速逻辑保持不变
            if (data.Action.Equals("SpeedtestReply", StringComparison.OrdinalIgnoreCase) && _sw != null)
            {
                _sw.Stop();
                double rttMs = _sw.Elapsed.TotalMilliseconds;
                AppendLog($"[测速] 往返时延(RTT) = {rttMs:F3} ms");
                _sw = null;
            }

            // 2. 【新增】触发事件，通知等待的线程
            OnMessageReceived?.Invoke(data);
        }

        private void OnConnectionLost(string msg)
        {
            IsConnected = false;
            AppendLog($"[断开] {msg}");
            MyBoardCard.MyLogAService.Info($"OnConnectionLost，连接断开: {msg}");

        }

        // 线程安全追加日志
        public void AppendLog(string text)
        {
            //App.Current.Dispatcher.BeginInvoke(() =>
            //    LogText += $"{DateTime.Now:HH:mm:ss.fff}  {text}{Environment.NewLine}");
            Console.WriteLine($"{_serverIp}：{text}");
        }

    }
}
