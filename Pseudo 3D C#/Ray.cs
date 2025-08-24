using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pseudo_3D_game
{
    //Результат RayCasting
    class Ray
    {
        //Сторона клетки в которую ударился луч
        static public int TopSide = 0;
        static public int LeftSide = 1;
        static public int RightSide = 2;
        static public int BottomSide = 3;

        public float Distance;
        public Point HitedMapCell;
        public int HitSide;
        public Ray(float distance, Point hitedMapCell, int hitSide)
        {
            Distance = distance;
            HitedMapCell = hitedMapCell;
            HitSide = hitSide;
        }
    }
}
