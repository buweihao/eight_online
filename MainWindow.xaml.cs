using BoardCardControl;
using System.ComponentModel;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace BoardCardControl
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        MyBoardCard MyBoardCard = null;
        public MainWindow()
        {
            InitializeComponent();
            var vm = new MainWindowViewModel();

            vm.MyBoardCard_ = new MyBoardCard(MyLogPanelControl);
            this.DataContext = vm;
            MyBoardCard = vm.MyBoardCard_ as MyBoardCard;
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {

        }

        private void Button_Click_1(object sender, RoutedEventArgs e)
        {
            MyBoardCard.GetLeagleData(out var productCode);
            //Console.WriteLine(productCode);
        }
    }
    //public class MyBoardCard : BoardCard
    //{
    //    public MyBoardCard(LogPanelControl owner) : base(owner)
    //    {
    //    }

    //    #region 需要重写
    //    public override bool GetLeagleData(out string productCode)
    //    {
    //        productCode = "DemoCode_123,https//:DemoCod_abc"; // 示例实现，返回一个固定的产品代码
    //        return true; // 示例实现，假设数据总是合法的
    //    }
    //    public override bool ActivatePositioningCamera(PositioningCameraCode positioningCameraCode, out PositionResult result, string fileName)
    //    {
    //        result = new PositionResult
    //        {
    //            FData = new double[] { 1.0, 2.0, 3.0 },
    //            ZData = new double[] { 4.0, 5.0, 6.0 }
    //        };
    //        return true;
    //    }

    //    public override bool InferIsOK(InspectionCameraCode inspectionCameraCode, out string productCode)
    //    {
    //        productCode = "DemoCode_123,https//:DemoCod_abc"; // 示例实现，返回一个固定的产品代码
    //        return true; // 示例实现，假设数据总是合法的
    //    }
    //    public override bool IsOKData(string productCode)
    //    {
    //        return true;
    //    }
    //    public override string PreGetPicName(string UpOrDn)
    //    {
    //        return $"{UpOrDn}{DateTime.Now}";
    //    }
    //    #endregion
    //}
}