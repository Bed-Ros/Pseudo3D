namespace Pseudo_3D_game
{
    class Vector2
    {
        public float X;
        public float Y;

        public Vector2(float x = 0, float y = 0)
        {
            X = x;
            Y = y;
        }
        //Расстояние
        public float Distance(Vector2 other)
        {
            return MathF.Sqrt(MathF.Pow(X - other.X, 2) + MathF.Pow(Y - other.Y, 2));
        }
        //Трансляция 
        public Vector2 Translate(Angle angle , float length = 1)
        {
            return new Vector2(X + MathF.Cos(angle.Radians) * length, Y + MathF.Sin(angle.Radians) * length);
        }
        //Возвращает аналогичную точку
        public PointF ToPointF()
        {
            return new PointF(X, Y);
        }
        //Возвращает аналогичную точку
        public Point ToPoint()
        {
            return new Point((int)X, (int)Y);
        }
        //Определение умножения Vector2 на число
        public static Vector2 operator *(Vector2 vector, float number)
        {
            return new Vector2(vector.X * number, vector.Y * number);
        }
        //Определение сложения Vector2 и число
        public static Vector2 operator +(Vector2 vector, float number)
        {
            return new Vector2(vector.X + number, vector.Y + number);
        }
        //Определение разности Vector2 и число
        public static Vector2 operator -(Vector2 vector, float number)
        {
            return vector + (-number);
        }
    }
}
