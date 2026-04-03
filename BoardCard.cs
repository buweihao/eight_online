using BoardCardControl;
using MappingControl;
using MyConfig;
using MyLog;
using MyTcpHelper.Interfaces;
using MyTcpHelper.Models;
using MyTcpHelper.Services;
using Newtonsoft.Json.Linq;
using OptiView.Communication.Models;
using PropertyChanged;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Shapes;

namespace BoardCardControl
{
    [AddINotifyPropertyChangedInterface]
    public class ButtonIsCanPress //用于前端按键的可否按下绑定
    {

        public bool IsCanTest { get; set; } = false;
        public bool IsCanStart { get; set; } = false;
        public bool IsCanPause { get; set; } = false;
        public bool IsCanStop { get; set; } = false;
        public bool IsCanRestart { get; set; } = false;
        public bool IsCanSysReset { get; set; } = false;
    }

    public class BoardCard
    {
        public static SerilogLoggerService MyLogAService { get; set; } = LogHelper.GetLogger("SystemA", "logs/a.log");

        public static bool isSingleLine { get; set; } = true;
        public ActivatePositioningCameraViewModel activatePositioningCameraViewModelA0Up;
        public ActivatePositioningCameraViewModel activatePositioningCameraViewModelA0Dn;
        public ActivatePositioningCameraViewModel activatePositioningCameraViewModelB0Up;
        public ActivatePositioningCameraViewModel activatePositioningCameraViewModelB0Dn;

        public ActivatePositioningCameraViewModel InspectionCameraViewModelA;
        public ActivatePositioningCameraViewModel InspectionCameraViewModelB;

        public ActivatePositioningCameraViewModel db;
        public UnitData unitData { get; set; } = null;//这个变量需要传递前端绑定的那个UnitData实例

        public ButtonIsCanPress buttonIsCanPress
        {
            get;
            set;
        } = new();

        public LogPanelControl _owner;
        public BoardCard(LogPanelControl owner)
        {
            _owner = owner;
            InitTcp();
            //MyLogAService.Info("系统启动");





        }
        private StringBuilder _jsonBufferForBoardCard = new StringBuilder();
        //public async Task HandleBoardCardMessage(TcpClient tcpClient, string jsonData)
        //{
        //    if (string.IsNullOrWhiteSpace(jsonData))
        //    {
        //        throw new Exception("收到的 jsonData 为空。");
        //    }

        //    // 验证 JSON 格式是否合法
        //    JsonDocument jsonDoc;
        //    try
        //    {
        //        jsonDoc = JsonDocument.Parse(jsonData);
        //    }
        //    catch (JsonException)
        //    {
        //        throw new Exception($"收到非法 JSON 数据: {jsonData}");
        //    }

        //    // 转换为 JsonElement 方便取字段
        //    JsonElement root = jsonDoc.RootElement;

        //    // 读取 Cmd 字段
        //    if (!root.TryGetProperty("Cmd", out JsonElement cmdElement))
        //    {
        //        throw new Exception("JSON 中缺少 Cmd 字段。");
        //    }

        //    string cmd = cmdElement.GetString();
        //    if (string.IsNullOrEmpty(cmd))
        //    {
        //        throw new Exception("Cmd 字段为空。");
        //    }


        //    // 根据 Cmd 执行不同逻辑
        //    switch (cmd)
        //    {
        //        case "Msg_filepic":
        //            await Handle_Msg_filepic(jsonData, unitData);
        //            break;

        //        case "Msg_data":
        //            await Handle_Msg_data(jsonData);
        //            break;

        //        case "Msg_text":
        //            Handle_Msg_text(jsonData);
        //            break;

        //        case "Msg_ctl":
        //            Handle_Msg_ctl(jsonData, buttonIsCanPress);
        //            break;

        //        case "Msg_camera":
        //            Handle_Msg_camera(jsonData);
        //            break;

        //        case "Msg_rstdata":
        //            await Handle_Msg_rstdata(jsonData);
        //            break;

        //        default:
        //            throw new Exception($"未知的 Cmd 类型: {cmd}");
        //    }
        //}

        private async Task HandleBoardCardMessage(TcpClient tcpClient, string jsonData)
        {
            // 将接收到的数据追加到缓冲区
            _jsonBufferForBoardCard.Append(jsonData.Replace(" ", ""));

            try
            {
                // 正则表达式匹配完整的 JSON 对象，确保花括号匹配完整
                string pattern = @"\{(?:[^{}]|(?<Open>\{)|(?<-Open>\}))*\}";
                string bufferData = _jsonBufferForBoardCard.ToString();
                var matches = Regex.Matches(bufferData, pattern);

                if (matches.Count > 0)
                {
                    // 用于记录最后一个匹配结束的位置
                    int lastIndex = 0;
                    foreach (Match match in matches)
                    {
                        // 如果匹配的是完整的 JSON 对象，进行处理
                        if (match.Success)
                        {
                            string jsonObject = match.Value;
                            lastIndex = match.Index + match.Length; // 记录最新的处理位置

                            // 解析 JSON 中的 Cmd 字段，执行相应处理
                            var matchCmd = regex_Cmd.Match(jsonObject);
                            if (matchCmd.Success)
                            {
                                string cmd = matchCmd.Groups[1].Value;
                                Console.WriteLine($"收到{jsonData}");
                                switch (cmd)
                                {
                                    case "Msg_filepic":
                                        // 修改 jsonData -> jsonObject
                                        await Handle_Msg_filepic(jsonObject, unitData);
                                        break;

                                    case "Msg_data":
                                        await Handle_Msg_data(jsonObject);
                                        break;

                                    case "Msg_text":
                                        // 修改 jsonData -> jsonObject
                                        Handle_Msg_text(jsonObject);
                                        break;

                                    case "Msg_ctl":
                                        Handle_Msg_ctl(jsonObject, buttonIsCanPress);
                                        break;

                                    case "Msg_camera":
                                        Handle_Msg_camera(jsonObject);
                                        break;

                                    case "Msg_rstdata":
                                        await Handle_Msg_rstdata(jsonObject);
                                        break;

                                    default:
                                        throw new Exception($"未知的 Cmd 类型: {cmd}");
                                }
                            }
                            else
                            {
                                Console.WriteLine("无法解析 Cmd 字段。");
                            }
                        }
                    }

                    // 将缓冲区中已经处理的部分移除，保留未完整的部分
                    _jsonBufferForBoardCard.Remove(0, lastIndex);
                }
                // 如果没有匹配到完整 JSON 对象，则等待后续数据
                else
                {
                    Console.WriteLine("未能匹配到完整的 JSON 对象，等待更多数据...");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"处理 JSON 数据{jsonData}时发生异常: {ex.Message}");
                Console.WriteLine("堆栈信息: ");
                Console.WriteLine(ex.StackTrace);
            }
        }

        //回复板卡对图元信息的请求
        private async Task Handle_Msg_filepic(string SourceJson, UnitData unitData)
        {

            // 解析 JSON 数据
            var jsonObject = JObject.Parse(SourceJson);

            // 提取 Cmd 和 cDev 信息（可根据需要使用）
            //string cmd = jsonObject["Cmd"]?.ToString() ?? "UnknownCmd";
            //string cDev = jsonObject["cDev"]?.ToString() ?? "UnknownDevice";


            //unitData.MasterComputer2BoardCardLog.Debug($"处理命令: {cmd}, 设备: {cDev}");

            // 初始化图元信息变量，默认赋值
            string up_actfileName = string.Empty;
            string dn_actfileName = string.Empty;
            string[] up_picName_A = Array.Empty<string>();
            int[] up_picDb_A = Array.Empty<int>();
            string[] up_picName_B = Array.Empty<string>();
            int[] up_picDb_B = Array.Empty<int>();
            string[] dn_picName_A = Array.Empty<string>();
            int[] dn_picDb_A = Array.Empty<int>();
            string[] dn_picName_B = Array.Empty<string>();
            int[] dn_picDb_B = Array.Empty<int>();

            string selectedLine = string.Empty;
            string selectedUpDn = string.Empty;

            // 处理上标刻机图元信息
            await Task.Run(async () =>
            {
                // 异步获取上标刻机图元信息
                up_actfileName = unitData.up_actfileName ?? up_actfileName;
                up_picName_A = unitData.up_picName_A ?? up_picName_A;
                up_picDb_A = unitData.up_picDb_A ?? up_picDb_A;
                up_picName_B = unitData.up_picName_B ?? up_picName_B;
                up_picDb_B = unitData.up_picDb_B ?? up_picDb_B;
                // 异步获取下标刻机图元信息
                dn_actfileName = unitData.dn_actfileName ?? dn_actfileName;
                dn_picDb_A = unitData.dn_picDb_A ?? dn_picDb_A;
                dn_picName_A = unitData.dn_picName_A ?? dn_picName_A;
                dn_picDb_B = unitData.dn_picDb_B ?? dn_picDb_B;
                dn_picName_B = unitData.dn_picName_B ?? dn_picName_B;

                selectedLine = unitData.selectedLine == "A" ? "0" :
                               unitData.selectedLine == "B" ? "1" : "2";

                selectedUpDn = unitData.selectedUpDn == "正" ? "0" :
                               unitData.selectedUpDn == "反" ? "1" : "2";

                if (unitData.selectedLine != "AB")
                    isSingleLine = true;
            });

            // 组合信息
            string JsonContainer = string.Empty;
            BuildJson_Msg_filepic(out JsonContainer, SourceJson, up_actfileName, dn_actfileName, up_picName_A, up_picName_B, dn_picName_A, dn_picName_B, up_picDb_A, up_picDb_B, dn_picDb_A, dn_picDb_B, int.Parse(selectedLine), int.Parse(selectedUpDn));

            // 发图元信息给板卡
            SendToBoardCard(JsonContainer);
        }
        // 2. 定义用于记录上一次 cSn 的静态变量
        private static string _lastCSn = string.Empty;
        private static string _lastCDEv = string.Empty;

        // 3. 定义专门用于 cSn 校验的锁对象
        private static readonly object _snLock = new object();

        //请求标刻工位所需的数据、检测相机工位所需NG结果、定位相机的相片名字

        private async Task Handle_Msg_data(string SourceJson)
        {
            //MyLogAService.Info($"收到板卡数据请求：{SourceJson}");
            string JsonContainer = string.Empty;

            int cTresult = 1; // 默认剔除
            string[] dbData = { "" };
            string fpicAdd = "";
            string bpicAdd = "";

            try
            {
                // 解析 JSON 数据
                var jsonObject = JObject.Parse(SourceJson);

                // 提取 cSn
                string cSn = jsonObject["cSn"]?.ToObject<string>() ?? "0";
                string cDev = jsonObject["cDev"]?.ToObject<string>() ?? "0";

                // ================== 新增：重复数据过滤逻辑 ==================
                // 加锁是为了防止并发时，两个线程同时读到旧的 _lastCSn
                lock (_snLock)
                {
                    if (cSn == _lastCSn && cDev == _lastCDEv)
                    {
                        //MyLogAService.Warn($"Handle_Msg_data检测到重复的 cSn: {cSn} -- cDev:{cDev}，忽略本次请求。");
                        return; // 直接返回，不进行后续处理
                    }
                    // 如果不相同，更新记录
                    _lastCSn = cSn;
                    _lastCDEv = cDev;
                }
                // ==========================================================

                int cData = jsonObject["cData"]?.ToObject<int>() ?? 0;
                int cTest = jsonObject["cTest"]?.ToObject<int>() ?? 0;
                bool fcamEn = jsonObject["fcamEn"]?.ToObject<bool>() ?? false;
                bool bcamEn = jsonObject["bcamEn"]?.ToObject<bool>() ?? false;

                // 定义用于存储任务的列表
                var tasks = new List<Task>();

                // 1. 数据库任务
                if (cData == 1)
                {
                    tasks.Add(Task.Run(() =>
                    {
                        GetLeagleData(out var Product);
                        dbData = Product.Split(',');
                    }));
                }

                // 2. 算法检测任务
                if (cTest == 1)
                {
                    tasks.Add(Task.Run(() =>
                    {
                        // 注意：这里 Enum.Parse 可能抛出异常，建议放在 try-catch 块中或确保 cDev 合法
                        if (InferIsOK((InspectionCameraCode)Enum.Parse(typeof(InspectionCameraCode), cDev), out var product))
                        {
                            if (IsOKData(product))
                            {
                                cTresult = 0; // 合法，不剔除
                            }
                        }
                    }));
                }

                // 等待所有耗时任务完成
                await Task.WhenAll(tasks);

                // 3. 图片命名逻辑
                if (fcamEn) fpicAdd = PreGetPicName($"{cDev}Up");
                if (bcamEn) bpicAdd = PreGetPicName($"{cDev}Dn");

                // 4. 组装回复
                BuildJson_Msg_data(out JsonContainer, SourceJson, dbData, cTresult, fpicAdd, bpicAdd);

                // 5. 原子计数 (您之前的需求)
                //MyLogAService.Info($"回复板卡{JsonContainer}");

                // 6. 发送数据 (注意：此处调用您之前定义的 SendToBoardCard 方法，该方法内部最好已经加了锁)
                // 建议：SendToBoardCard(tcpClient, ref JsonContainer); 
                // 由于您这里只传了一个参数，请确保 SendToBoardCard 内部获取了正确的 TcpClient 实例
                SendToBoardCard(JsonContainer);

            }
            catch (Exception ex)
            {
                MyLogAService.Error($"处理Msg_data消息时发生异常: {ex.Message}");
            }
        }

        private void BuildJson_Msg_data(out string Json_Container, string SourceJson, string[] dbData, int cTresult, string fpicAdd, string bpicAdd)
        {
            JObject jObject = JObject.Parse(SourceJson);
            JObject jObject2 = new JObject
            {
                ["Cmd"] = jObject["Cmd"],
                ["cSn"] = jObject["cSn"],
                ["cDev"] = jObject["cDev"],
                ["Data"] = new JObject()
            };
            jObject2["Data"]["cTresult"] = cTresult;
            if (true)
            {
                jObject2["Data"]["dbData"] = JArray.FromObject(dbData);
            }

            bool flag = true;
            bool flag2 = true;
            if (flag)
            {
                jObject2["Data"]["fpicAdd"] = fpicAdd;
            }

            if (flag2)
            {
                jObject2["Data"]["bpicAdd"] = bpicAdd;
            }

            Json_Container = jObject2.ToString();
        }

        //打印板卡的调试信息到前端
        private string Handle_Msg_text(string SourceJson)
        {
            // 解析 JSON 数据
            var jsonObject = JObject.Parse(SourceJson);

            // 提取 Content
            string? content = jsonObject["Content"]?.ToString();

            if (string.IsNullOrEmpty(content))
                throw new Exception("Content 字段为空。");

            PrintToFont(content);
            return content;
        }

        //控制前端按钮的可否按下
        private void Handle_Msg_ctl(string SourceJson, ButtonIsCanPress buttonIsCanPress)
        {
            //需要将内容赋值到页面的按钮的可否按下的属性buttonIsCanPress上

            // 解析 JSON 数据
            var jsonObject = JObject.Parse(SourceJson);

            // 遍历 JSON 对象中的每个键值对
            foreach (var property in jsonObject)
            {
                if (property.Key != "Cmd" && property.Key != "cDev")
                {
                    bool value = bool.Parse(property.Value.ToString());
                    switch (property.Key)
                    {
                        case "Test": buttonIsCanPress.IsCanTest = value; break;
                        case "Start": buttonIsCanPress.IsCanStart = value; break;
                        case "Pause": buttonIsCanPress.IsCanPause = value; break;
                        case "Stop": buttonIsCanPress.IsCanStop = value; break;
                        case "Restart": buttonIsCanPress.IsCanRestart = value; break;
                        case "sysReset": buttonIsCanPress.IsCanSysReset = value; break;
                    }
                }
            }
        }
        // 2. 定义用于记录上一次 cSn 的静态变量
        private static string _lastCSn_ = string.Empty;
        private static string _lastCDEv_ = string.Empty;
        // 3. 定义专门用于 cSn 校验的锁对象
        private static readonly object _snLock_ = new object();
        //定位相机拍照并返回Z轴和F轴数据
        private async Task Handle_Msg_camera(string SourceJson)
        {
            double[] aZData = null;
            double[] aFData = null;
            double[] bZData = null;//下
            double[] bFData = null;//下

            // 解析 JSON 数据
            var jsonObject = JObject.Parse(SourceJson);

            //提取aAddpic
            string aAddpic = jsonObject["aAddpic"]?.ToObject<string>();
            //提取bAddpic
            string bAddpic = jsonObject["bAddpic"]?.ToObject<string>();
            //提取cDev
            string cDev = jsonObject["cDev"]?.ToObject<string>();
            string cSn = jsonObject["cSn"]?.ToObject<string>() ?? "0";


            MyLogAService.Info($"收到Msg_camera板卡：{SourceJson}");

            lock (_snLock_)
            {
                if (cSn == _lastCSn_ && cDev == _lastCDEv_)
                {
                    MyLogAService.Warn($"Handle_Msg_camera检测到重复的 cSn: {cSn} -- cDev:{cDev}，aAddpic:{aAddpic}，bAddpic:{bAddpic}忽略本次请求。");
                    return; // 直接返回，不进行后续处理
                }
                // 如果不相同，更新记录
                _lastCSn_ = cSn;
                _lastCDEv_ = cDev;
            }


            var tasks = new List<Task>();

            // 异步操作 aAddpic
            if (!string.IsNullOrWhiteSpace(aAddpic))//请求下相机拍照，数据给到aZData
            {
                MyLogAService.Info($"************************请求{cDev}下相机拍照，名字：{aAddpic}");

                tasks.Add(Task.Run(async () =>
                {
                    //请求cDev线上定位相机拍照，并且按名字存储
                    ActivatePositioningCamera((PositioningCameraCode)Enum.Parse(typeof(PositioningCameraCode), cDev + "Dn"), out var result, aAddpic);
                    aZData = result.FData;
                    aFData = result.ZData;
                }));
            }
            // 异步操作 bAddpic
            if (!string.IsNullOrWhiteSpace(bAddpic))
            {
                MyLogAService.Info($"\"************************请求{cDev}上相机拍照,名字：{bAddpic}");
                tasks.Add(Task.Run(async () =>
                {
                    //请求cDev线上定位相机拍照，并且按名字存储
                    ActivatePositioningCamera((PositioningCameraCode)Enum.Parse(typeof(PositioningCameraCode), cDev + "Up"), out var result, bAddpic);
                    bFData = result.ZData;
                    bZData = result.FData;
                }));
            }

            // 等待所有异步任务完成
            await Task.WhenAll(tasks);

            // 打包成 Json
            _BuildJson_Msg_camera(out var JsonContainer, SourceJson, aZData, aFData, bZData, bFData);

            // 发送给板卡
            SendToBoardCameraCard(JsonContainer);

            //测试时打印查看
            //Console.WriteLine(SourceJson);
            //Console.WriteLine(JsonContainer);
            MyLogAService.Info($"回复Msg_camera板卡：{JsonContainer}");


        }

        private async Task Handle_Msg_rstdata(string SourceJson)
        {
            string s = string.Empty;
            BuildJson_Msg_rstdata(out s, SourceJson);
            SendToBoardCard(s);
        }

        #region 需要重写的方法

        #region 算法
        //根据A线B线号让对应检测相机拍照算出当前工位产品是否NG,并返回数据,只指定线不指定上下，因为上下是一起触发的，无需指定
        public virtual bool InferIsOK(InspectionCameraCode inspectionCameraCode, out string productCode)
        {
            throw new Exception("未重写方法GetIsOK");
        }

        //根据PositioningCameraCode枚举让对应定位相机拍照并返回Z轴和F轴数据,相片按传入的名字fileName存储,PositionResult的意义问刘旺
        public virtual bool ActivatePositioningCamera(PositioningCameraCode positioningCameraCode, out PositionResult result, string fileName)
        {
            throw new Exception("未重写方法ActivatePositioningCamera");
        }
        #endregion

        #region 数据库
        //数据库取一条合法的数据返回给板卡
        public virtual bool GetLeagleData(out string productCode)
        {
            throw new Exception("未重写方法GetLeagleData");
        }

        //数据库判断传入的检测相机拍到的产品数据是否OK
        public virtual bool IsOKData(string productCode)
        {
            throw new Exception("未重写方法IsOKData");
        }

        #endregion

        //给定位相机一会要拍的照片预定一个相片名字,UpOrDn的取值为"A0Up"、"A0Dn"、"B0Up"、"B0Dn"
        public virtual string PreGetPicName(string UpOrDn)
        {
            throw new Exception("未重写方法PreGetPicName");
        }

        //打印板卡信息到前端
        public virtual void PrintToFont(string msg)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                _owner.AppendLog(msg); // 使用传入的实例调用
            });
        }

        #endregion
        //把字符串发给板卡
        public void SendToBoardCard(string JsonContainer)
        {
            Task.Run(() =>
            {
                SendToBoardCard_(_tcpModel.clientA.Client, ref JsonContainer);
            });
        }

        public void SendToBoardCameraCard(string JsonContainer)
        {
            Task.Run(() =>
            {
                SendToBoardCard_(_tcpModel.clientC.Client, ref JsonContainer);
            });
        }


        public void SendSysResetToPLC1()
        {
            //发送#reset给PLC1
            string s = "#reset";
            byte[] data = Encoding.UTF8.GetBytes(s);
            if (CheckTcpClient(_tcpModel.clientB.Client))
            {
                _tcpModel.clientB.Client.GetStream().Write(data, 0, data.Length);
            }
        }

        #region 业务无关
        public readonly ConfigHelper _configHelper = new ConfigHelper();

        private IMyTcpHelperService _tcpService;
        public MyTcpHelperModel _tcpModel;
        private void InitTcp()
        {
            _tcpService = new TcpHelperService();
            _tcpModel = new MyTcpHelperModel(_tcpService);

            _tcpModel.clientA = new TcpClientHolder();
            _tcpModel.clientB = new TcpClientHolder();
            _tcpModel.clientC = new TcpClientHolder();

            var boardcard = new TcpConfig(
                ip: _configHelper.GetValue("ServeBoardCardIP"),
                port: int.Parse(_configHelper.GetValue("ServeBoardCardPort")),
                mode: MyTcpHelperModel.Server,
                clientHolder: _tcpModel.clientA,
                handler: HandleBoardCardMessage,
                delay: 100,
                allowedIPs: new string[] { _configHelper.GetValue("BoardCardIP") }
            );
            var plc = new TcpConfig(
                ip: _configHelper.GetValue("PLCIP"),
                port: int.Parse(_configHelper.GetValue("PLCPort")),
                mode: MyTcpHelperModel.Client, // 客户端连接PLC１
                clientHolder: _tcpModel.clientB,
                handler: null,
                delay: 100
            );
            var boardcard_camera = new TcpConfig(
                ip: _configHelper.GetValue("ServeBoardCardIP"),
                port: int.Parse(_configHelper.GetValue("ServeBoardCardCameraPort")),
                mode: MyTcpHelperModel.Server,
                clientHolder: _tcpModel.clientC,
                handler: HandleBoardCardMessage,
                delay: 100,
                allowedIPs: new string[] { _configHelper.GetValue("BoardCardIP") }
            );


            _tcpModel.iMyTcpHelperService.StartTcpConnections(new TcpConfig[]
            {
                boardcard,plc,boardcard_camera
            });

            #region 这里混入相机，同事写的代码
            activatePositioningCameraViewModelA0Up = new ActivatePositioningCameraViewModel(_configHelper.GetValue("activatePositioningCameraViewModelA0UpIP"), _configHelper.GetValue("activatePositioningCameraViewModelA0DnPort"));
            activatePositioningCameraViewModelA0Dn = new ActivatePositioningCameraViewModel(_configHelper.GetValue("activatePositioningCameraViewModelA0DnIP"), _configHelper.GetValue("activatePositioningCameraViewModelA0UpPort"));
            activatePositioningCameraViewModelB0Up = new ActivatePositioningCameraViewModel(_configHelper.GetValue("activatePositioningCameraViewModelB0UpIP"), _configHelper.GetValue("activatePositioningCameraViewModelB0UpPort"));
            activatePositioningCameraViewModelB0Dn = new ActivatePositioningCameraViewModel(_configHelper.GetValue("activatePositioningCameraViewModelB0DnIP"), _configHelper.GetValue("activatePositioningCameraViewModelB0DnPort"));

            InspectionCameraViewModelA = new ActivatePositioningCameraViewModel(_configHelper.GetValue("InspectionCameraViewModelAIP"), _configHelper.GetValue("InspectionCameraViewModelAPort"));
            InspectionCameraViewModelB = new ActivatePositioningCameraViewModel(_configHelper.GetValue("InspectionCameraViewModelBIP"), _configHelper.GetValue("InspectionCameraViewModelBPort"));

            #endregion

            # region 这里混入数据库，同时写的代码
            db = new ActivatePositioningCameraViewModel(_configHelper.GetValue("dbIP"), _configHelper.GetValue("dbPort"));

            db._comm.DataReceived += handle;

            #endregion




        }
        public void handle(ClientData data)
        {
            //单线跑,剩1条停
            if(data.Action == "RW" && data.Value =="0" && isSingleLine)
            {
                string command = "{\"Cmd\":\"Msg_ctl\",\"Subcmd\":\"Stop\"}";
                SendToBoardCard(command);
            }
            //双线跑，剩3条停
            if (data.Action == "RW" && data.Value == "2" && !isSingleLine)
            {
                string command = "{\"Cmd\":\"Msg_ctl\",\"Subcmd\":\"Stop\"}";
                SendToBoardCard(command);
            }
        }

        #endregion

        #region 工具方法
        //private void BuildJson_Msg_filepic(out string Json_Container, string SourceJson, string up_actfileName, string dn_actfileName, string[] up_picName_A, string[] up_picName_B, string[] dn_picName_A, string[] dn_picName_B, int[] up_picDb_A, int[] up_picDb_B, int[] dn_picDb_A, int[] dn_picDb_B)
        //{
        //    JObject jObject = JObject.Parse(SourceJson);
        //    JObject jObject2 = new JObject
        //    {
        //        ["Cmd"] = jObject["Cmd"],
        //        ["cDev"] = jObject["cDev"]
        //    };
        //    JObject obj = new JObject { ["actfileName"] = up_actfileName };
        //    object[] content = up_picName_A;
        //    obj["picName_A"] = new JArray(content);
        //    obj["picDb_A"] = new JArray(up_picDb_A);
        //    content = up_picName_B;
        //    obj["picName_B"] = new JArray(content);
        //    obj["picDb_B"] = new JArray(up_picDb_B);
        //    JObject value = obj;
        //    jObject2["cUpData"] = value;

        //    JObject obj2 = new JObject { ["actfileName"] = dn_actfileName };
        //    object[] content_ = dn_picName_A;
        //    obj2["picName_A"] = new JArray(content_);
        //    obj2["picDb_A"] = new JArray(dn_picDb_A);
        //    content_ = dn_picName_B;
        //    obj2["picName_B"] = new JArray(content_);
        //    obj2["picDb_B"] = new JArray(dn_picDb_B);
        //    JObject value2 = obj2;
        //    jObject2["cDnData"] = value2;

        //    Json_Container = jObject2.ToString();
        //}

        public void BuildJson_Msg_filepic(out string Json_Container, string SourceJson,
            string up_actfileName, string dn_actfileName,
            string[] up_picName_A, string[] up_picName_B,
            string[] dn_picName_A, string[] dn_picName_B,
            int[] up_picDb_A, int[] up_picDb_B,
            int[] dn_picDb_A, int[] dn_picDb_B,
            int cLine, int cDir)
        {
            var json = JObject.Parse(SourceJson);

            // --- 新增逻辑开始 ---
            // 根据 cDir 计算相机使能状态
            // cDir: 0(仅上), 1(仅下), 2(上下都要)
            bool upCamEn = (cDir == 0 || cDir == 2);
            bool dnCamEn = (cDir == 1 || cDir == 2);
            bool tCamEn = true; // 固定为 true
                                // --- 新增逻辑结束 ---

            var responseJson = new JObject
            {
                ["Cmd"] = json["Cmd"],
                ["cDev"] = json["cDev"],
                // 添加新增的字段
                ["upCamEn"] = upCamEn,
                ["dnCamEn"] = dnCamEn,
                ["tCamEn"] = tCamEn
            };

            // 处理上标刻机数据
            if (cDir == 0 || cDir == 2)
            {
                var cUpData = new JObject
                {
                    ["actfileName"] = up_actfileName,
                    ["picName_A"] = new JArray(up_picName_A),
                    ["picDb_A"] = new JArray(up_picDb_A),
                    ["picName_B"] = new JArray(up_picName_B),
                    ["picDb_B"] = new JArray(up_picDb_B)
                };
                responseJson["cUpData"] = cUpData;
            }

            // 处理下标刻机数据
            if (cDir == 1 || cDir == 2)
            {
                var cDnData = new JObject
                {
                    ["actfileName"] = dn_actfileName,
                    ["picName_A"] = new JArray(dn_picName_A),
                    ["picDb_A"] = new JArray(dn_picDb_A),
                    ["picName_B"] = new JArray(dn_picName_B),
                    ["picDb_B"] = new JArray(dn_picDb_B)
                };
                responseJson["cDnData"] = cDnData;
            }

            // 将 cLine 和 cDir 添加到 JSON 中
            responseJson["cLine"] = cLine;
            responseJson["cDir"] = cDir;

            // Convert the constructed JObject to a string
            Json_Container = responseJson.ToString();
        }


        private void BuildJson_Msg_rstdata(out string Json_Container, string SourceJson)
        {
            JObject jObject = JObject.Parse(SourceJson);
            JObject jObject2 = new JObject
            {
                ["Cmd"] = "Msg_rstdata",
                ["cDev"] = jObject["cDev"],
                ["result"] = 0
            };
            Json_Container = jObject2.ToString();
        }

        private void _BuildJson_Msg_camera(out string Json_Container, string SourceJson,
            double[] aZData, double[] aFData, double[] bZData, double[] bFData)
        {
            var json = JObject.Parse(SourceJson);

            // 添加相机数据字段
            json["aZData"] = new JArray(aZData);
            json["aFData"] = new JArray(aFData);
            json["bZData"] = new JArray(bZData);
            json["bFData"] = new JArray(bFData);

            // 移除 aAddpic 和 bAddpic 字段，如果存在
            json.Remove("aAddpic");
            json.Remove("bAddpic");

            // 将 JSON 对象转换为字符串
            Json_Container = json.ToString();
        }
        private readonly object _sendSyncRoot = new object();
        public void SendToBoardCard_(TcpClient tcpClient, ref string JsonMessage)
        {

            if (!CheckTcpClient(tcpClient))
            {
                Console.WriteLine("板卡套接字不可用...");
                return;
            }
            lock (_sendSyncRoot)
            {
                try
                {
                    //获取流
                    NetworkStream networkStream = tcpClient.GetStream();

                    // 将 JSON 数据转为字节流
                    byte[] responseBytes = Encoding.UTF8.GetBytes(JsonMessage);

                    if (networkStream.CanWrite)
                    {
                        //发送请求
                        try
                        {
                            // 发送数据到客户端
                            networkStream.Write(responseBytes, 0, responseBytes.Length);
                            networkStream.Flush();
                            // 使用正则表达式提取 Cmd 字段
                            try
                            {
                                // 格式化日志
                                //Console.WriteLine($"向板卡发送了 {GetCmd(JsonMessage)}");
                                Console.WriteLine($"向板卡发送了 {JsonMessage}");
                            }
                            catch (Exception ex)
                            {
                                Console.WriteLine($"正则解析 Cmd 时发生错误: {ex.Message}");
                            }


                            //清除缓存
                            JsonMessage = string.Empty;

                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"发送数据时发生错误: {ex.Message}");
                        }
                    }

                }
                catch (IOException ex)
                {
                    Console.WriteLine($"连接已关闭，异常: {ex.Message}");
                }
                catch (SocketException ex)
                {
                    Console.WriteLine($"Socket 异常: {ex.Message}");
                }
            }

        }
        public bool CheckTcpClient(TcpClient tcpClient)
        {
            // 检查 TcpClient 是否为 null
            if (tcpClient == null)
            {
                Console.WriteLine("TcpClient 未初始化。");
                return false;
            }

            // 检查是否已连接
            if (!tcpClient.Connected)
            {
                Console.WriteLine("TcpClient 未连接到服务器。");
                return false;
            }

            try
            {
                if (tcpClient.Client.Poll(0, SelectMode.SelectRead) && tcpClient.Available == 0)
                {
                    // 对方关闭了连接
                    //Console.WriteLine("Disconnected!");
                    return false;
                }
            }
            catch
            {
                Console.WriteLine("Disconnected by exception");
            }


            // 检查 NetworkStream 是否可用
            try
            {
                var stream = tcpClient.GetStream();
                if (!stream.CanRead || !stream.CanWrite)
                {
                    Console.WriteLine("TcpClient 的网络流不可用。");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"检查 TcpClient 网络流时发生异常: {ex.Message}");
                return false;
            }

            return true;
        }
        public static string GetCmd(string json)
        {
            // 使用 regex_Cmd 正则表达式来匹配 JSON 字符串中的 "Cmd" 字段
            var match = regex_Cmd.Match(json);

            // 如果匹配成功，返回 "Cmd" 字段的值，否则返回 "UnknownCmd"
            return match.Success ? match.Groups[1].Value : "UnknownCmd";
        }
        public static Regex regex_Cmd = new Regex(@"""Cmd"":\s*""([^""]+)""", RegexOptions.Compiled);

        #endregion

    }

    public enum PositioningCameraCode
    {
        A0Up, A0Dn, B0Up, B0Dn
    }

    public enum InspectionCameraCode
    {
        A0, B0
    }



    /// <summary>
    /// 定位相机拍一张图需要返回的内容，具体含义询问程序员
    /// </summary>
    public class PositionResult
    {
        public double[] ZData;
        public double[] FData;
    }
}
