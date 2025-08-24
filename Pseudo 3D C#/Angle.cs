namespace Pseudo_3D_game
{
    class Angle
    {
        public Angle(float degrees = 0) { angle = degrees; }
        float angle;
        //Угол в градусах
        public float Degrees
        {
            get => angle;
            set
            {
                angle = value % 360;
                if (angle < 0) angle += 360;
            }
        }
        //Угол в радианах
        public float Radians
        {
            get => (float)(Math.PI * Degrees / 180);
            set { Degrees = (float)(180 * value / Math.PI); }
        }
        //Сумма угла и числа
        static public Angle operator +(Angle a, float number)
        {
            Angle result = new Angle(a.Degrees);
            result.Degrees += number;
            return result;
        }
        //Разница угла и числа
        static public Angle operator -(Angle a, float number)
        {
            Angle result = new Angle(a.Degrees);
            result.Degrees -= number;
            return result;
        }
    }
}
