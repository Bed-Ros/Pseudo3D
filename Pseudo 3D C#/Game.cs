using System.Diagnostics;

namespace Pseudo_3D_game
{
    class Game
    {
        Size FrameSize = new Size(1920, 1080);
        public Map MyMap = new Map();
        public bool Paused = false;
        Task MainTask;
        Font FpsFont = new Font("Arial", 10);
        SolidBrush FpsBrush = new SolidBrush(Color.Black);
        SolidBrush BackgroundFpsBrush = new SolidBrush(Color.White);

        public Game()
        {
            Globals.MainImage = new Bitmap(FrameSize.Width, FrameSize.Height);
            MainTask = Task.Run(Start);
        }
        ~Game()
        {
            MainTask.Dispose();
        }
        //Пауза
        public void Pause()
        {
            if (Paused) Paused = false;
            else Paused = true;
        }
        //Основной цикл
        void Start()
        {
            Stopwatch FrameTime = new Stopwatch();
            FrameTime.Start();
            while (true)
            {
                MyMap.PaintMap();
                MyMap.PaintPlayer();
                PaintFirstPirsonView2();
                FrameTime.Stop();
                PaintFrameRate(FrameTime.ElapsedMilliseconds);
                FrameTime.Restart();
                PaintOnForm();
                //Когда игрок дошел до выхода
                if (MyMap.Exit.Y == (int)Math.Floor(MyMap.MyPlayer.Position.Y) && MyMap.Exit.X == (int)Math.Floor(MyMap.MyPlayer.Position.X))
                {
                    //Создаем новую карту
                    MyMap = new Map();
                }
            }
        }
        //Отрисовка на форму
        void PaintOnForm()
        {
            using (Graphics g = Graphics.FromImage(Globals.MainImage))
            {
                g.DrawImage(Globals.MapImage, new Point(0, 0));
            }
            Program.MainForm.Invoke(new Action(() => { Program.MainForm.BackgroundImage = Globals.MainImage; Program.MainForm.Refresh(); }));
        }
        //Пишет FPS
        void PaintFrameRate(long frameTimeMilliseconds)
        {
            int Fps = (int)(1000 / frameTimeMilliseconds);
            using (Graphics g = Graphics.FromImage(Globals.MainImage))
            {
                Rectangle rect = new Rectangle(Globals.MainImage.Width - 70, 0, 70, 16);
                g.FillRectangle(BackgroundFpsBrush, rect);
                g.DrawString(Fps.ToString() + " FPS", FpsFont, FpsBrush, rect);
            }
        }
        //Рисует вид от первого лица (Классический RayCasting)
        void PaintFirstPirsonView()
        {
            using (Graphics g = Graphics.FromImage(Globals.MainImage))
            {
                //Очищаем кадр
                g.Clear(Color.White);
                //Начальная позиция из которой отправится первый луч
                Vector2 BeginPosition = MyMap.MyPlayer.Position.Translate(MyMap.MyPlayer.Sight, MyMap.MyPlayer.Diameter / 2);
                BeginPosition = BeginPosition.Translate(MyMap.MyPlayer.Sight - 90, MyMap.MyPlayer.Diameter / 2);
                //Для всех лучей взгляда игрока
                for (int ray = 0; ray < MyMap.MyPlayer.ViewResolution; ray++)
                {
                    //Угол под которым отправится луч
                    Angle angle = MyMap.MyPlayer.Sight - MyMap.MyPlayer.Fov / 2 + (float)(ray + 0.5) / (float)MyMap.MyPlayer.ViewResolution * MyMap.MyPlayer.Fov;
                    //Точка отправления текущего луча
                    Vector2 Position = BeginPosition.Translate(MyMap.MyPlayer.Sight + 90, (float)(ray) / (float)MyMap.MyPlayer.ViewResolution * MyMap.MyPlayer.Diameter);
                    //Отправка луча
                    Ray castedRay = MyMap.RayCasting(Position, angle, MyMap.MyPlayer.MaxViewDistance, true);
                    //Высота стены
                    int WallHeight = (int)(Globals.MainImage.Height / castedRay.Distance);
                    //Ширина стены
                    int WallWight = Globals.MainImage.Width / MyMap.MyPlayer.ViewResolution;
                    //Текущий прямугольник
                    Rectangle CurentRectangle = new Rectangle(ray * WallWight, (Globals.MainImage.Height - WallHeight) / 2, WallWight, WallHeight);
                    //Цвет стены
                    int rgb = (int)(castedRay.Distance / MyMap.MyPlayer.MaxViewDistance * 255);
                    //Рисуем стену
                    g.FillRectangle(new SolidBrush(Color.FromArgb(rgb, rgb, rgb)), CurentRectangle);
                }
            }
        }
        //Рисует вид от первого лица (Текстурированные стены)
        void PaintFirstPirsonView2()
        {
            using (Graphics g = Graphics.FromImage(Globals.MainImage))
            {
                //Очищаем кадр
                g.Clear(Color.White);
                //Предыдущий луч
                Ray PrevRay = null;
                //Для всех лучей взгляда игрока
                for (int ray = 0; ray < MyMap.MyPlayer.ViewResolution; ray++)
                {
                    //Угол под которым отправится луч
                    Angle angle = MyMap.MyPlayer.Sight - MyMap.MyPlayer.Fov / 2 + (float)(ray) / (float)MyMap.MyPlayer.ViewResolution * MyMap.MyPlayer.Fov;
                    //Отправка луча
                    Ray castedRay = MyMap.RayCasting(MyMap.MyPlayer.Position, angle, MyMap.MyPlayer.MaxViewDistance);
                    //Если предыдущий луч указывал в другую стену
                    if (PrevRay == null || (PrevRay.HitedMapCell != castedRay.HitedMapCell | PrevRay.HitSide != castedRay.HitSide))
                    {
                        //Координаты стены на карте
                        Vector2 LeftWallBorderCoord = new Vector2();
                        Vector2 RightWallBorderCoord = new Vector2();
                        if (castedRay.HitSide == Ray.TopSide)
                        {
                            LeftWallBorderCoord = new Vector2(castedRay.HitedMapCell.X + 1, castedRay.HitedMapCell.Y);
                            RightWallBorderCoord = new Vector2(castedRay.HitedMapCell.X, castedRay.HitedMapCell.Y);
                        }
                        if (castedRay.HitSide == Ray.LeftSide)
                        {
                            LeftWallBorderCoord = new Vector2(castedRay.HitedMapCell.X, castedRay.HitedMapCell.Y);
                            RightWallBorderCoord = new Vector2(castedRay.HitedMapCell.X, castedRay.HitedMapCell.Y + 1);
                        }
                        if (castedRay.HitSide == Ray.RightSide)
                        {
                            LeftWallBorderCoord = new Vector2(castedRay.HitedMapCell.X + 1, castedRay.HitedMapCell.Y + 1);
                            RightWallBorderCoord = new Vector2(castedRay.HitedMapCell.X + 1, castedRay.HitedMapCell.Y);
                        }
                        if (castedRay.HitSide == Ray.BottomSide)
                        {
                            LeftWallBorderCoord = new Vector2(castedRay.HitedMapCell.X, castedRay.HitedMapCell.Y + 1);
                            RightWallBorderCoord = new Vector2(castedRay.HitedMapCell.X + 1, castedRay.HitedMapCell.Y + 1);
                        }
                        //Рисуем лучи до границ видимых стен
                        using (Graphics gg = Graphics.FromImage(Globals.MapImage))
                        {
                            gg.DrawLine(new Pen(Color.Green), (MyMap.MyPlayer.Position * MyMap.CellSize).ToPoint(), (LeftWallBorderCoord * MyMap.CellSize).ToPoint());
                            gg.DrawLine(new Pen(Color.Green), (MyMap.MyPlayer.Position * MyMap.CellSize).ToPoint(), (RightWallBorderCoord * MyMap.CellSize).ToPoint());
                        }

                        //Разница по координатам
                        float LeftAlfaX = LeftWallBorderCoord.X - MyMap.MyPlayer.Position.X;
                        float LeftAlfaY = LeftWallBorderCoord.Y - MyMap.MyPlayer.Position.Y;
                        float RightAlfaX = RightWallBorderCoord.X - MyMap.MyPlayer.Position.X;
                        float RightAlfaY = RightWallBorderCoord.Y - MyMap.MyPlayer.Position.Y;
                        //Углы под которыми расположены границы стены
                        Angle LeftWallBorderAngle = new Angle();
                        LeftWallBorderAngle.Radians = MathF.Acos(LeftAlfaX / MyMap.MyPlayer.Position.Distance(LeftWallBorderCoord));
                        if (LeftWallBorderCoord.Y < MyMap.MyPlayer.Position.Y) LeftWallBorderAngle.Degrees *= -1;
                        Angle RightWallBorderAngle = new Angle();
                        RightWallBorderAngle.Radians = MathF.Acos(RightAlfaX / MyMap.MyPlayer.Position.Distance(RightWallBorderCoord));
                        if (RightWallBorderCoord.Y < MyMap.MyPlayer.Position.Y) RightWallBorderAngle.Degrees *= -1;

                        using (Graphics gg = Graphics.FromImage(Globals.MapImage))
                        {
                            gg.DrawLine(new Pen(Color.Blue), (MyMap.MyPlayer.Position * MyMap.CellSize).ToPoint(), (MyMap.MyPlayer.Position.Translate(LeftWallBorderAngle) * MyMap.CellSize).ToPoint());
                            gg.DrawLine(new Pen(Color.Blue), (MyMap.MyPlayer.Position * MyMap.CellSize).ToPoint(), (MyMap.MyPlayer.Position.Translate(RightWallBorderAngle) * MyMap.CellSize).ToPoint());
                        }

                        //Высоты границ стены
                        int HeightLeftWallBorder = (int)(Globals.MainImage.Height / (MyMap.MyPlayer.Position.Distance(LeftWallBorderCoord) * MathF.Cos(MyMap.MyPlayer.Sight.Radians - LeftWallBorderAngle.Radians)));
                        int HeightRightWallBorder = (int)(Globals.MainImage.Height / (MyMap.MyPlayer.Position.Distance(RightWallBorderCoord) * MathF.Cos(MyMap.MyPlayer.Sight.Radians - RightWallBorderAngle.Radians)));
                        //Координаты стены на экране
                        int LeftWallBorderX = (int)(Globals.MainImage.Width * ((LeftWallBorderAngle.Degrees - (MyMap.MyPlayer.Sight.Degrees - MyMap.MyPlayer.Fov / 2)) / MyMap.MyPlayer.Fov));
                        int RightWallBorderX = (int)(Globals.MainImage.Width * ((RightWallBorderAngle.Degrees - (MyMap.MyPlayer.Sight.Degrees - MyMap.MyPlayer.Fov / 2)) / MyMap.MyPlayer.Fov));
                        int LeftWallBorderTopY = (Globals.MainImage.Height - HeightLeftWallBorder) / 2;
                        int LeftWallBorderBottomY = LeftWallBorderTopY + HeightLeftWallBorder;
                        int RightWallBorderTopY = (Globals.MainImage.Height - HeightRightWallBorder) / 2;
                        int RightWallBorderBottomY = RightWallBorderTopY + HeightRightWallBorder;
                        Point[] PointsToPaint = {
                            new Point (LeftWallBorderX,LeftWallBorderTopY), //Левый верхний
                            new Point (RightWallBorderX,RightWallBorderTopY),//Правый верхний
                            new Point (RightWallBorderX,RightWallBorderBottomY),//Правый нижний
                            new Point (LeftWallBorderX,LeftWallBorderBottomY) ,//Левый нижний
                            };
                        //Цвет стены
                        int rgb = (int)(castedRay.Distance / MyMap.MyPlayer.MaxViewDistance * 255);
                        //Рисуем стену
                        g.FillPolygon(new SolidBrush(Color.FromArgb(rgb, rgb, rgb)), PointsToPaint);
                    }
                    //Запоминаем луч
                    PrevRay = castedRay;
                }
            }
        }
    }
}

