using MyConfig;
using MyTcpHelper.Interfaces;
using MyTcpHelper.Models;
using MyTcpHelper.Services;
using Newtonsoft.Json.Linq;
using PropertyChanged;
using SqlSugar;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using BoardCardControl;
using static BoardCardControl.LogPanelControl;
using MappingControl;

namespace BoardCardControl
{
    /// <summary>
    /// LogPanelControl.xaml 的交互逻辑
    /// </summary>
    public partial class LogPanelControl : UserControl
    {
        #region 依赖属性
        public UnitData MyUnitData
        {
            get => (UnitData)GetValue(AProperty);
            set => SetValue(AProperty, value);
        }

        public static readonly DependencyProperty AProperty =
            DependencyProperty.Register(
                nameof(MyUnitData),
                typeof(UnitData),
                typeof(LogPanelControl),
                new FrameworkPropertyMetadata(
                    default(UnitData),
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));
        public MyBoardCard? MyBoardCard_
        {
            get => (MyBoardCard?)GetValue(MyBoardCardProperty);
            set => SetValue(MyBoardCardProperty, value);
        }

        public static readonly DependencyProperty MyBoardCardProperty =
            DependencyProperty.Register(
                nameof(MyBoardCard_),
                typeof(MyBoardCard),
                typeof(LogPanelControl),
                new FrameworkPropertyMetadata(
                    default(MyBoardCard),
                    FrameworkPropertyMetadataOptions.BindsTwoWayByDefault
                    ));
        #endregion

        //数据库句柄

        //算法句柄


        public LogPanelControl()
        {
            InitializeComponent();

            Loaded += MappingConfigControl_Loaded;


        }
        private void MappingConfigControl_Loaded(object sender, RoutedEventArgs e)
        {
            if (MyUnitData == null)
            {
                Console.WriteLine("❌ UnitData is null — 绑定可能未成功");
            }
            else
            {
                Console.WriteLine($"✅ UnitData 已绑定成功: {MyUnitData}");
                // 如果 UnitData 有属性，比如 Name，可打印验证
                Console.WriteLine($"UnitData.Name = {MyUnitData.up_actfileName}");
                MyBoardCard_.unitData = MyUnitData;
            }
        }





        // ========== 对外暴露的方法 ==========
        /// <summary>
        /// 追加一条日志到文本框末尾（自动换行，带时间戳）。
        /// 你也可以去掉时间戳，按需求改。
        /// </summary>
        public void AppendLog(string msg)
        {
            if (string.IsNullOrWhiteSpace(msg))
                return;

            string line = $"[{DateTime.Now:HH:mm:ss}] {msg}";
            if (LogTextBox.Text.Length == 0)
            {
                LogTextBox.Text = line;
            }
            else
            {
                LogTextBox.Text += Environment.NewLine + line;
            }

            // 滚动到最后一行
            LogTextBox.ScrollToEnd();
        }

        /// <summary>
        /// 清空日志框。
        /// </summary>
        public void ClearLog()
        {
            LogTextBox.Clear();
        }

        // ========== 清空按钮点击 ==========
        private void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            ClearLog();
        }

        // ========== 六个按钮的点击事件向外转发 ==========
        // 思路：外部窗口可以订阅这些事件来做事，比如 control.Btn1Clicked += ...
        public event EventHandler Btn1Clicked;
        public event EventHandler Btn2Clicked;
        public event EventHandler Btn3Clicked;
        public event EventHandler Btn4Clicked;
        public event EventHandler Btn5Clicked;
        public event EventHandler Btn6Clicked;

        private void Btn0_Click(object sender, RoutedEventArgs e)
        {
            MappingConfigControl.Visibility = Visibility.Visible; ComfirmButton.Visibility = Visibility.Visible;
            //清空MyUnitDate
            //MyUnitData = new UnitData();

        }
        private void Comfirm_Click(object sender, RoutedEventArgs e)
        {
            MappingConfigControl.Visibility = Visibility.Hidden; ComfirmButton.Visibility = Visibility.Hidden;
        }

        private void Btn1_Click(object sender, RoutedEventArgs e)
        {
            Btn1Clicked?.Invoke(this, EventArgs.Empty);
            string data = "{\"Cmd\":\"Msg_ctl\",\"Subcmd\":\"Test\"}";
            MyBoardCard_.SendToBoardCard(data);
        }

        private void Btn2_Click(object sender, RoutedEventArgs e)
        {
            Btn2Clicked?.Invoke(this, EventArgs.Empty);
            string data = "{\"Cmd\":\"Msg_ctl\",\"Subcmd\":\"Start\"}";
            MyBoardCard_.SendToBoardCard(data);

        }

        private void Btn3_Click(object sender, RoutedEventArgs e)
        {
            Btn3Clicked?.Invoke(this, EventArgs.Empty);
            string data = "{\"Cmd\":\"Msg_ctl\",\"Subcmd\":\"Pause\"}";

            MyBoardCard_.SendToBoardCard(data);
        }

        private void Btn4_Click(object sender, RoutedEventArgs e)
        {
            Btn4Clicked?.Invoke(this, EventArgs.Empty);
            string data = "{\"Cmd\":\"Msg_ctl\",\"Subcmd\":\"Restart\"}";


            MyBoardCard_.SendToBoardCard(data);
        }

        private void Btn5_Click(object sender, RoutedEventArgs e)
        {
            Btn5Clicked?.Invoke(this, EventArgs.Empty);
            string data = "{\"Cmd\":\"Msg_ctl\",\"Subcmd\":\"Stop\"}";

            MyBoardCard_.SendToBoardCard(data);
        }

        private void Btn6_Click(object sender, RoutedEventArgs e)
        {
            Btn6Clicked?.Invoke(this, EventArgs.Empty);
            string data = "{\"Cmd\":\"Msg_ctl\",\"Subcmd\":\"sysReset\"}";
            MyBoardCard_.SendToBoardCard(data);
            MyBoardCard_.SendSysResetToPLC1();
        }



    }

    public partial class MyBoardCard : BoardCard
    {
        public MyBoardCard(LogPanelControl owner) : base(owner)
        {
        }


    }


}
