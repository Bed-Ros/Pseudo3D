using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Pseudo_3D_game
{
    public abstract class MazeGenerator
    {
        //Лабиринт в виде бинарного двумерного массива 
        protected bool[,] Maze = { };
        //Флаг указывающий обязаны ли быть вход и выход в левом верхнем углу и в правом нижнем углу соответственно
        //(Если false, то вход - любая точка, а выход последний тупик, который образовался в ходе алгоритма создания лабиринта)
        public bool FromTopLeftToBottomRight = false;
        //Вход в лабиринт
        public Point Enter { get; protected set; }
        //Выход из лабиринта
        public Point Exit { get; protected set; }
        //Выводит лабиринт в консоль
        public void PrintMaze()
        {
            for (int line = 0; line < Maze.GetLength(1); line++)
            {
                for (int cell = 0; cell < Maze.GetLength(0); cell++)
                {
                    if (Enter.X == cell && Enter.Y == line)
                    {
                        Console.BackgroundColor = ConsoleColor.Green;
                        Console.Write(' ');
                        Console.BackgroundColor = ConsoleColor.Black;
                    }
                    else if (Exit.X == cell && Exit.Y == line)
                    {
                        Console.BackgroundColor = ConsoleColor.Magenta;
                        Console.Write(' ');
                        Console.BackgroundColor = ConsoleColor.Black;
                    }
                    else if (Maze[cell, line]) Console.Write('#');
                    else Console.Write(' ');
                }
                Console.WriteLine();
            }
        }
        //Заполняет лабиринт стенами или пустым пространством
        protected void FillMaze(bool wall)
        {
            for (int line = 0; line < Maze.GetLength(1); line++)
            {
                for (int cell = 0; cell < Maze.GetLength(0); cell++)
                {
                    Maze[cell, line] = wall;
                }
            }
        }
        //Возвращает карту в формате карт данного приложения
        public string[] GetMap()
        {
            string[] result = new string[Maze.GetLength(0)];
            for (int line = 0; line < Maze.GetLength(1); line++)
            {
                StringBuilder sb = new StringBuilder();
                for (int cell = 0; cell < Maze.GetLength(0); cell++)
                {                  
                    if(Maze[cell, line]) sb.Append(Map.Wall);
                    else sb.Append(Map.EmptySpace);
                }
                result[line] =sb.ToString();
            }
            return result;
        }
        //Создает лабиринт
        public abstract void CreateMaze(int wight, int hight, bool printSteps = false);
    }

    //Создает лабиринт по алгоритму Прима
    public class PrimMazeGenerator : MazeGenerator
    {
        public override void CreateMaze(int wight, int hight, bool printSteps = false)
        {
            Maze = new bool[wight / 2 * 2 + 1, hight / 2 * 2 + 1];
            FillMaze(true);
            if (FromTopLeftToBottomRight)
            {
                Enter = new Point(1, 1);
            }
            else
            {
                Random rand = new Random();
                int beginX = rand.Next(wight / 2);
                int beginY = rand.Next(hight / 2);
                Enter = new Point(beginX * 2 + 1, beginY * 2 + 1);
            }
            Maze[Enter.X, Enter.Y] = false;
            PrimeAlgoritm(printSteps);
        }
        void PrimeAlgoritm(bool printSteps)
        {
            List<Point> PointsInWork = new List<Point>() { Enter };
            Random rand = new Random();
            while (PointsInWork.Count > 0)
            {
                Point point = PointsInWork[rand.Next(PointsInWork.Count)];
                int x = point.X;
                int y = point.Y;

                //Выводить ли шаги
                if (printSteps)
                {
                    PrintMaze();
                    Console.ReadLine();
                }
                //Кандидаты в точки которые нужно превратить в корридоры
                List<Point> PathToCandidates = new List<Point>(){
                new Point(x + 1, y),
                new Point(x - 1, y),
                new Point(x, y + 1),
                new Point(x, y - 1),};
                List<Point> Candidates = new List<Point>(){
                new Point(x + 2, y),
                new Point(x - 2, y),
                new Point(x, y + 2),
                new Point(x, y - 2),};
                //Подходящие пути
                List<Point> Chosen = new List<Point>();
                List<Point> PathToChosen = new List<Point>();
                //Выбираем точки, которые стены и находятся в пределах лабиринта
                for (int i = 0; i < Candidates.Count; i++)
                {
                    try
                    {
                        if (Maze[Candidates[i].X, Candidates[i].Y])
                        {
                            Chosen.Add(Candidates[i]);
                            PathToChosen.Add(PathToCandidates[i]);
                        }
                    }
                    catch (IndexOutOfRangeException) { }
                }
                //Если выбрана хотя бы одна точка
                if (Chosen.Count > 0)
                {
                    //Выбираем путь
                    int n = rand.Next(Chosen.Count);
                    //Прокладываем путь
                    Maze[PathToChosen[n].X, PathToChosen[n].Y] = false;
                    Maze[Chosen[n].X, Chosen[n].Y] = false;
                    //Добавляем новую точку
                    PointsInWork.Add(Chosen[n]);
                }
                else
                {
                    //Удаляем путь, который зашел в тупик
                    PointsInWork.Remove(point);
                }
                //Сохраняем последний тупик, который был создан
                if (!FromTopLeftToBottomRight && PointsInWork.Count == 1)
                {
                    Exit = PointsInWork[0];
                }
            }
            if (FromTopLeftToBottomRight) Exit = new Point(Maze.GetLength(0) - 2, Maze.GetLength(1) - 2);
        }
    }
}
