namespace Pseudo_3D_game
{
    class Map
    {
        public Player MyPlayer; //Игрок карты
        public int CellSize = 50; //Размер ячейки в пикселях 
        public Point PlayerSpawn;
        public Point Exit;
        //Уровень и его обозначения
        public const char EmptySpace = ' ';
        public const char Wall = 'W';
        public string[] level;

        //Кисти и цвета
        SolidBrush WallBrush = new SolidBrush(Color.Green);
        SolidBrush ExitBrush = new SolidBrush(Color.Blue);
        Pen WallOuterPen = new Pen(Color.Black);
        SolidBrush PlayerBrush = new SolidBrush(Color.Green);
        Pen GazeDirectionPen = new Pen(Color.Blue);
        Pen FovLimitsPen = new Pen(Color.Black);
        Color FloorColor = Color.White;

        public Map()
        {
            //PrimMazeGenerator gen = new PrimMazeGenerator();
            //gen.CreateMaze(20, 20);
            //level = gen.GetMap();
            //PlayerSpawn = gen.Enter;
            //Exit = gen.Exit;
            PlayerSpawn = new Point(2, 2);
            Exit = new Point();
            level = new string[]{
                "WWWWWWWWWWWWWWWWWWWW",
                "W                  W",
                "W                  W",
                "W        W         W",
                "W                  W",
                "W                  W",
                "W                  W",
                "WWWWWWWWWWWWWWWWWWWW",
                    };
            MyPlayer = new Player(this, new Vector2(PlayerSpawn.X, PlayerSpawn.Y));
            Globals.MapImage = new Bitmap(level[0].Length * CellSize, level.Length * CellSize);
        }
        //Рисует карту
        public void PaintMap()
        {
            using (Graphics g = Graphics.FromImage(Globals.MapImage))
            {
                g.Clear(FloorColor);
                for (int line = 0; line < level.Length; line++)
                {
                    for (int cell = 0; cell < level[line].Length; cell++)
                    {
                        if (level[line][cell] == Wall)
                        {
                            Rectangle CurentRectangle = new Rectangle(cell * CellSize, line * CellSize, CellSize, CellSize);
                            g.FillRectangle(WallBrush, CurentRectangle);
                            g.DrawRectangle(WallOuterPen, CurentRectangle);
                        }
                    }
                }
                g.FillRectangle(ExitBrush, CellSize * Exit.X, CellSize * Exit.Y, CellSize, CellSize);
            }
        }
        //Рисует игрока
        public void PaintPlayer()
        {
            using (Graphics MainGraphics = Graphics.FromImage(Globals.MapImage))
            {
                Vector2 q = MyPlayer.Position * CellSize;
                float d = MyPlayer.Diameter * CellSize;
                //Игрок
                MainGraphics.FillEllipse(PlayerBrush, q.X - d / 2, q.Y - d / 2, d, d);
                //Направления взгляда игрока
                //for (int ray = 0; ray < MyPlayer.ViewResolution; ray++)
                //{
                //    Angle angle = MyPlayer.Sight - (float)(MyPlayer.Fov / 2) + (float)((ray + 0.5) / MyPlayer.ViewResolution * MyPlayer.Fov);
                //    MainGraphics.DrawLine(GazeDirectionPen, q.ToPoint(), q.Translate(angle, RayCasting(MyPlayer.Position, angle, MyPlayer.MaxViewDistance).Distance * CellSize).ToPoint());
                //}
                //Ограничения FOV
                MainGraphics.DrawLine(FovLimitsPen, q.ToPoint(), q.Translate(MyPlayer.Sight - MyPlayer.Fov / 2, MyPlayer.MaxViewDistance * CellSize).ToPoint());
                MainGraphics.DrawLine(FovLimitsPen, q.ToPoint(), q.Translate(MyPlayer.Sight + MyPlayer.Fov / 2, MyPlayer.MaxViewDistance * CellSize).ToPoint());

            }
        }
        //Высчитывает расстояние до припятствия
        public Ray RayCasting(Vector2 beginPoint, Angle angle, float maxDistance, bool paint = false)
        {
            //Точка начала луча в координатах карты
            Point CurentMapPoint = new Point((int)Math.Floor(beginPoint.X), (int)Math.Floor(beginPoint.Y));
            //Расстояния(перпендикуляр) от начальной точки до перпендикуляра
            float perpX = 0;
            float perpY = 0;
            //Предположительные стороны, которые может ударить луч
            int sideX = -1;
            int sideY = -1;
            //Шаг по Y
            int stepY = 0;
            if (0 < angle.Degrees & angle.Degrees < 180)
            {
                stepY = 1;
                perpY = MathF.Ceiling(beginPoint.Y) - beginPoint.Y;
                sideY = Ray.TopSide;
            }
            else if (180 < angle.Degrees & angle.Degrees < 360)
            {
                stepY = -1;
                perpY = beginPoint.Y - MathF.Floor(beginPoint.Y);
                sideY = Ray.BottomSide;
            }
            //Шаг по X
            int stepX = 0;
            if (90 < angle.Degrees & angle.Degrees < 270)
            {
                stepX = -1;
                perpX = beginPoint.X - MathF.Floor(beginPoint.X);
                sideX = Ray.RightSide;
            }
            else if ((270 < angle.Degrees & angle.Degrees <= 360) | (0 <= angle.Degrees & angle.Degrees < 90))
            {
                stepX = 1;
                perpX = MathF.Ceiling(beginPoint.X) - beginPoint.X;
                sideX = Ray.LeftSide;
            }
            //Длина луча до сетки
            float rayX = 0;
            float rayY = 0;
            //Итоговая сторона стены
            int resultSide = -1;
            while (level[CurentMapPoint.Y][CurentMapPoint.X] != Wall & Math.Min(rayY, rayX) <= maxDistance)
            {
                //Длина луча от начальной точки до сетки
                rayX = MathF.Abs(perpX / MathF.Cos(angle.Radians));
                rayY = MathF.Abs(perpY / MathF.Sin(angle.Radians));
                if (float.IsNaN(rayX)) rayX = maxDistance;
                if (float.IsNaN(rayY)) rayY = maxDistance;
                //Сравниваем лучи от начальной точки до сетки и выбираем какая клетка следующая
                if (rayX < rayY)
                {
                    CurentMapPoint.X += stepX;
                    perpX++;
                    resultSide = sideX;
                }
                else
                {
                    CurentMapPoint.Y += stepY;
                    perpY++;
                    resultSide = sideY;
                }
            }
            Ray result = new Ray(Math.Min(rayY, rayX), CurentMapPoint, resultSide);
            if (result.Distance > maxDistance) result.Distance = maxDistance;
            if (result.Distance == 0) result.Distance = 0.0001F;
            if (paint)
            {
                using (Graphics g = Graphics.FromImage(Globals.MapImage))
                {
                    g.DrawLine(GazeDirectionPen, (beginPoint * CellSize).ToPoint(), (beginPoint.Translate(angle, result.Distance) * CellSize).ToPointF());
                }
            }
            return result;
        }
    }
}
