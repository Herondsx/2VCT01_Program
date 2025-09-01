using OfficeOpenXml;
using System.Windows;

namespace _2VCT01_Program
{

    public partial class App : Application
    {
        static App()
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
        }
    }
}