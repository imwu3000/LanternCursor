using System;
using System.Windows.Forms;
using System.Reflection;

[assembly: AssemblyTitle("雪铃 · 圣诞老人鼠标特效")]
[assembly: AssemblyProduct("Santa Cursor")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace Santa {
static partial class Program {
    [STAThread] static void Main(string[] args) {
        try { Win.SetProcessDpiAwarenessContext(new IntPtr(-4)); }
        catch (EntryPointNotFoundException) { Win.SetProcessDPIAware(); }
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
#if TEST
        if (args.Length > 0 && args[0] != "--tray") { Proof.Run(args[0]); return; }
#endif
        Start(args);
    }
    static partial void Start(string[] args);
}
}
