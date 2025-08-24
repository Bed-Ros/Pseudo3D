using System.Numerics;

namespace Pseudo_3D_game
{
    class Player
    {
        public Vector2 Position; //Позиция игрока        
        float StepSize =0.05F; //Размер шага
        public float MaxViewDistance = 15; //Максимальная дальность прорисовки
        public Angle Sight = new Angle(); //Угол куда направлен взгяд
        public int Fov = 90; //Пол зрения в градусах        
        public int ViewResolution = 640; //Количество лучей(прямоугольников)
        public float Diameter = 0.75F; //Диаметр игрока
        Map MyMap; //Карта, на которой находится игрок
        Task ActionsTask;

        //Флаги продолжительных действий
        public bool Forward;
        public bool Back;
        public bool Left;
        public bool Right;

        public Player(Map map, Vector2 beginPosition)
        {
            MyMap = map;
            Position = beginPosition;
            ActionsTask =Task.Run(DoActions);
        }
        ~Player()
        {
            ActionsTask.Dispose();
        }
        //Выполняет продолжительные действия
        void DoActions()
        {
            while (true)
            {
                Vector2 NewPosition = Position;
                if (Forward) { NewPosition = NewPosition.Translate(Sight, StepSize); }
                if (Back) { NewPosition = NewPosition.Translate(Sight + 180, StepSize); }
                if (Left) { NewPosition = NewPosition.Translate(Sight - 90, StepSize); }
                if (Right) { NewPosition = NewPosition.Translate(Sight + 90, StepSize); }

                if (MyMap.level[(int)Math.Floor(NewPosition.Y)][(int)Math.Floor(NewPosition.X)] != Map.Wall) Position = NewPosition;
                else if (MyMap.level[(int)Math.Floor(Position.Y)][(int)Math.Floor(NewPosition.X)] != Map.Wall) Position = new Vector2(NewPosition.X, Position.Y);
                else if (MyMap.level[(int)Math.Floor(NewPosition.Y)][(int)Math.Floor(Position.X)] != Map.Wall) Position = new Vector2(Position.X, NewPosition.Y);
                Thread.Sleep(1);
            }
        }
        //Поворот направо
        public void TurnRight(float angel = 1)
        {
            Sight.Degrees += angel;
            NormalizeAngle();
        }
        //Поворот налево
        public void TurnLeft(float angel = 1)
        {
            TurnRight(-angel);
        }
        //Нормализация угла
        void NormalizeAngle()
        {
            Sight.Degrees %= 360;
            if (Sight.Degrees < 0) Sight.Degrees += 360;
        }
    }
}
