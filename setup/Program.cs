using System;
using System.Linq;
using System.Windows.Forms;

namespace BorderFXSetup;

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        bool uninstall = args.Any(a => a.Equals("--uninstall", StringComparison.OrdinalIgnoreCase));
        Application.Run(new SetupForm(uninstall));
    }
}
