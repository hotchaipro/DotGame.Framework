using System.Runtime.Versioning;
using System.Threading.Tasks;
using DotGame.Framework.Web;

namespace MyGame;

[SupportedOSPlatform("browser")]
internal static partial class Program
{
    public static async Task Main()
    {
        var engine = new WebGameEngine();
        await engine.RunAsync(new MainGame());
    }
}
