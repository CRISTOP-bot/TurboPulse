using System;
using System.Windows;

namespace TurboPulse
{
    public class App
    {
        [STAThread]
        static void Main()
        {
            var app = new Application();
            app.Startup += (s, e) =>
            {
                var game = new RacingGame();
                game.Show();
            };
            app.Run();
        }
    }
}
