namespace Pseudo_3D_game
{
    internal static class Program
    {
        public static MainForm MainForm;
        public static Game MyGame;

        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();
            MainForm = new MainForm();            
            MyGame = new Game();
            Application.Run(MainForm);
        }
    }
}