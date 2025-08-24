namespace Pseudo_3D_game
{
    public partial class MainForm : Form
    {        
        Point FreezedCursor;
        public MainForm()
        {
            InitializeComponent();
            SetFreezedCursor();            
        }
        //Устанавливает позицию замороженного курсора
        void SetFreezedCursor()
        {
            FreezedCursor = new Point(Width / 2 + Top, Height / 2 + Left);
        }
        //При загрузке формы
        private void MainForm_Load(object sender, EventArgs e)
        {
            Cursor.Position = FreezedCursor;
            WindowState= FormWindowState.Maximized;
        }
        //Обработка нажатия кнопок
        private void MainForm_KeyDown(object sender, KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.W:
                    Program.MyGame.MyMap.MyPlayer.Forward = true;
                    break;
                case Keys.A:
                    Program.MyGame.MyMap.MyPlayer.Left = true;
                    break;
                case Keys.S:
                    Program.MyGame.MyMap.MyPlayer.Back = true;
                    break;
                case Keys.D:
                    Program.MyGame.MyMap.MyPlayer.Right = true;
                    break;
                case Keys.Escape:
                    Program.MyGame.Pause();
                    break;
                default:
                    break;
            }
        }
        //Обработка отжатия кнопок
        private void MainForm_KeyUp(object sender, KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.W:
                    Program.MyGame.MyMap.MyPlayer.Forward = false;
                    break;
                case Keys.A:
                    Program.MyGame.MyMap.MyPlayer.Left = false;
                    break;
                case Keys.S:
                    Program.MyGame.MyMap.MyPlayer.Back = false;
                    break;
                case Keys.D:
                    Program.MyGame.MyMap.MyPlayer.Right = false;
                    break;
                default:
                    break;
            }
        }
        //Обработка движения мыши
        private void MainForm_MouseMove(object sender, MouseEventArgs e)
        {
            if (!Program.MyGame.Paused)
            {
                if (Cursor.Position.X < FreezedCursor.X) Program.MyGame.MyMap.MyPlayer.TurnLeft();
                else if (Cursor.Position.X > FreezedCursor.X) Program.MyGame.MyMap.MyPlayer.TurnRight();
                Cursor.Position = FreezedCursor;
            }
        }
        //При перемещении формы
        private void MainForm_LocationChanged(object sender, EventArgs e)
        {
            SetFreezedCursor();
        }
        //При изменении размера формы
        private void MainForm_SizeChanged(object sender, EventArgs e)
        {
            SetFreezedCursor();
        }
    }
}