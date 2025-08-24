package main

import (
	"bytes"
	"encoding/json"
	"github.com/hajimehoshi/ebiten/v2"
	"github.com/hajimehoshi/ebiten/v2/inpututil"
	ebitenVector "github.com/hajimehoshi/ebiten/v2/vector"
	"github.com/quartercastle/vector"
	"image"
	"image/color"
	_ "image/jpeg"
	"io"
	"log"
	"math"
	"math/rand"
	"os"
)

const (
	DEBUG        = false
	PlayerRadius = 0.3
	TargetRadius = 0.1
)

var (
	WallImage  *ebiten.Image
	FloorImage *ebiten.Image

	PlayerColor              = color.RGBA{G: 255, A: 255}
	SightColor               = color.RGBA{R: 255, G: 255, A: 255}
	DebugCollisionPointColor = color.RGBA{R: 255, A: 255}
	DebugCollisionWallColor  = color.RGBA{B: 255, A: 64}
	FinishColor              = color.RGBA{B: 255, A: 128}

	RenderMap = false
	NoClip    = false

	WindowHeight int
	WindowWidth  int

	RaysNumber int

	MazeHeight int
	MazeWight  int

	PlayerFov             float64
	PlayerMaxViewDistance float64

	PlayerStepSize float64
	PlayerRunSize  float64

	MouseSensitivity float64
)

type VisibleWall []image.Point

type Traveler struct {
	vector.Vector
	Angle              vector.Vector
	Target             vector.Vector
	CollisionsTiles    []image.Point
	CollisionsPoints   []vector.Vector
	RayWallDistances   []float64
	VisibleWalls       []VisibleWall
	RayTargetDistances []float64
}

type Tile struct {
	IsWall bool
}

type Game struct {
	Field              [][]Tile
	W                  int
	H                  int
	Player             *Traveler
	PrevCursorPosition vector.Vector
}

func NewGame(w, h int) *Game {

	if math.Mod(float64(w), 2) == 0 {
		w++
	}
	if math.Mod(float64(h), 2) == 0 {
		h++
	}

	result := &Game{
		H: h, W: w,
		Player: &Traveler{
			Angle:  vector.Vector{0, 1},
			Vector: vector.Vector{1.5, 1.5},
		},
	}
	result.Field = make([][]Tile, h)
	for y := 0; y < h; y++ {
		result.Field[y] = make([]Tile, w)
	}

	//Рамка
	for x := 0; x < w; x++ {
		result.Field[0][x].IsWall = true
		result.Field[h-1][x].IsWall = true
	}
	for y := 1; y < h-1; y++ {
		result.Field[y][0].IsWall = true
		result.Field[y][w-1].IsWall = true
	}
	//Всегда стены
	for y := 1; y < h-1; y++ {
		for x := 1; x < w-1; x++ {
			xIsEven := math.Mod(float64(x), 2) == 0
			yIsEven := math.Mod(float64(y), 2) == 0
			if xIsEven && yIsEven {
				result.Field[y][x].IsWall = true
			}
		}
	}

	result.RebootField()

	return result
}

type MazeTile struct {
	image.Point
	Passage image.Point
}

func MazeTileNeighbours(point image.Point, W, H int) []MazeTile {
	possibleTails := []MazeTile{
		{Point: image.Point{X: point.X - 2, Y: point.Y}, Passage: image.Point{X: point.X - 1, Y: point.Y}},
		{Point: image.Point{X: point.X + 2, Y: point.Y}, Passage: image.Point{X: point.X + 1, Y: point.Y}},
		{Point: image.Point{X: point.X, Y: point.Y - 2}, Passage: image.Point{X: point.X, Y: point.Y - 1}},
		{Point: image.Point{X: point.X, Y: point.Y + 2}, Passage: image.Point{X: point.X, Y: point.Y + 1}},
	}
	var result []MazeTile
	for _, tail := range possibleTails {
		if tail.X < 0 || tail.Y < 0 || W <= tail.X || H <= tail.Y {
			continue
		}
		result = append(result, tail)
	}
	return result
}

func (g *Game) RebootField() {
	maze := NewMaze(g.W-2, g.H-2)

	for y := 0; y < g.H-2; y++ {
		for x := 0; x < g.W-2; x++ {
			xIsEven := math.Mod(float64(x), 2) == 0
			yIsEven := math.Mod(float64(y), 2) == 0
			if (xIsEven || yIsEven) && (!xIsEven || !yIsEven) {
				_, ok := maze.OpenPasses[image.Point{X: x, Y: y}]
				if ok {
					g.Field[y+1][x+1].IsWall = false
				} else {
					g.Field[y+1][x+1].IsWall = true
				}
			}
		}
	}

	g.Player.Vector = vector.Vector{float64(maze.Start.X) + 1.5, float64(maze.Start.Y) + 1.5}
	g.Player.Target = vector.Vector{float64(maze.Finish.X) + 1.5, float64(maze.Finish.Y) + 1.5}
}

type Maze struct {
	OpenPasses map[image.Point]bool
	Start      image.Point
	Finish     image.Point
}

func NewMaze(W, H int) Maze {
	result := Maze{
		OpenPasses: make(map[image.Point]bool),
	}

	for {
		result.Start = image.Point{X: rand.Intn(W), Y: rand.Intn(H)}
		if math.Mod(float64(result.Start.X), 2) == 0 && math.Mod(float64(result.Start.Y), 2) == 0 {
			break
		}
	}

	stack := []image.Point{result.Start}
	visitedTiles := make(map[image.Point]bool)
	visitedTiles[result.Start] = true
	tilesToFinish := 0
	for {
		neighbours := MazeTileNeighbours(stack[len(stack)-1], W, H)
		var unvisitedNeighbours []MazeTile
		for _, neighbour := range neighbours {
			_, ok := visitedTiles[neighbour.Point]
			if !ok {
				unvisitedNeighbours = append(unvisitedNeighbours, neighbour)
			}
		}
		if len(unvisitedNeighbours) == 0 {
			stack = stack[:len(stack)-1]
			continue
		}
		randomNeighbour := unvisitedNeighbours[rand.Intn(len(unvisitedNeighbours))]
		visitedTiles[randomNeighbour.Point] = true
		result.OpenPasses[randomNeighbour.Passage] = true
		stack = append(stack, randomNeighbour.Point)

		if tilesToFinish < len(stack) {
			tilesToFinish = len(stack)
			result.Finish = stack[len(stack)-1]
		}

		if len(visitedTiles) == (W/2+1)*(H/2+1) {
			break
		}
	}

	return result
}

func (g *Game) Update() error {
	//Кнопки действий
	if inpututil.IsKeyJustPressed(ebiten.KeyPause) {
		NoClip = !NoClip
	}
	if inpututil.IsKeyJustPressed(ebiten.KeyM) {
		RenderMap = !RenderMap
	}

	//Шаг
	step := vector.Vector{0, 0}

	if ebiten.IsKeyPressed(ebiten.KeyW) {
		step = step.Add(g.Player.Angle)
	}
	if ebiten.IsKeyPressed(ebiten.KeyS) {
		step = step.Sub(g.Player.Angle)
	}
	if ebiten.IsKeyPressed(ebiten.KeyA) {
		step = step.Add(g.Player.Angle.Rotate(-math.Pi / 2))
	}
	if ebiten.IsKeyPressed(ebiten.KeyD) {
		step = step.Add(g.Player.Angle.Rotate(math.Pi / 2))
	}

	if ebiten.IsKeyPressed(ebiten.KeyShiftLeft) {
		g.Player.Vector = g.Player.Add(step.Unit().Scale(PlayerRunSize))
	} else {
		g.Player.Vector = g.Player.Add(step.Unit().Scale(PlayerStepSize))
	}

	//Поворот
	cursorX, cursorY := ebiten.CursorPosition()
	cursorVector := vector.Vector{float64(cursorX), float64(cursorY)}
	subResult := g.PrevCursorPosition.Sub(cursorVector)
	g.Player.Angle = g.Player.Angle.Rotate(-subResult.X() * MouseSensitivity)
	g.PrevCursorPosition = cursorVector

	//Колизия игрока со стенами
	if !NoClip {
		playerTile := image.Point{X: int(g.Player.X()), Y: int(g.Player.Y())}
		g.Player.CollisionsTiles = nil
		g.Player.CollisionsPoints = nil
		for offY := -1; offY <= 1; offY++ {
			for offX := -1; offX <= 1; offX++ {
				tailX := playerTile.X + offX
				tailY := playerTile.Y + offY
				if tailY < 0 || tailX < 0 || g.H <= tailY || g.W <= tailX {
					continue
				}

				if !g.Field[tailY][tailX].IsWall {
					continue
				}

				if DEBUG {
					g.Player.CollisionsTiles = append(g.Player.CollisionsTiles, image.Point{X: tailX, Y: tailY})
				}

				collision := vector.Vector{
					math.Max(float64(tailX), math.Min(float64(tailX+1), g.Player.X())),
					math.Max(float64(tailY), math.Min(float64(tailY+1), g.Player.Y())),
				}

				if DEBUG {
					g.Player.CollisionsPoints = append(g.Player.CollisionsPoints, collision)
				}

				collision = collision.Sub(g.Player.Vector)
				collisionLen := collision.Magnitude()
				if collisionLen <= PlayerRadius {
					g.Player.Vector = g.Player.Vector.Sub(collision.Unit().Scale(PlayerRadius - collisionLen))
				}

			}
		}
	}

	//Колизия игрока с целью
	if g.Player.Vector.Sub(g.Player.Target).Magnitude() <= PlayerRadius+TargetRadius {
		g.RebootField()
	}

	//RayCasting
	//columnW := WindowWidth / RaysNumber
	//columnH := int(float64(WindowHeight) / wallDistance)
	lastCell := image.Point{X: -1, Y: -1}
	//prevRayHitsWall := false
	g.Player.VisibleWalls = nil
	g.Player.RayWallDistances = nil
	g.Player.RayTargetDistances = nil
	rayDir := g.Player.Angle.Rotate(-PlayerFov / 2.0)
	for i := 0; i < RaysNumber; i++ {

		rayDir = rayDir.Rotate(PlayerFov / float64(RaysNumber)).Unit()

		//Стены
		rayUnitStepSize := vector.Vector{
			math.Sqrt(1 + (rayDir.Y()/rayDir.X())*(rayDir.Y()/rayDir.X())),
			math.Sqrt(1 + (rayDir.X()/rayDir.Y())*(rayDir.X()/rayDir.Y())),
		}
		mapCheck := image.Point{X: int(g.Player.X()), Y: int(g.Player.Y())}
		rayLen1D := vector.Vector{0, 0}
		var step_ image.Point

		if rayDir.X() < 0 {
			step_.X = -1
			rayLen1D[0] = (g.Player.Vector.X() - float64(mapCheck.X)) * rayUnitStepSize.X()
		} else {
			step_.X = 1
			rayLen1D[0] = (float64(mapCheck.X+1) - g.Player.Vector.X()) * rayUnitStepSize.X()
		}
		if rayDir.Y() < 0 {
			step_.Y = -1
			rayLen1D[1] = (g.Player.Vector.Y() - float64(mapCheck.Y)) * rayUnitStepSize.Y()
		} else {
			step_.Y = 1
			rayLen1D[1] = (float64(mapCheck.Y+1) - g.Player.Vector.Y()) * rayUnitStepSize.Y()
		}

		tileFound := false
		distance := PlayerMaxViewDistance
		for {
			if rayLen1D.X() < rayLen1D.Y() {
				mapCheck.X += step_.X
				distance = rayLen1D.X()
				rayLen1D[0] += rayUnitStepSize.X()
			} else {
				mapCheck.Y += step_.Y
				distance = rayLen1D.Y()
				rayLen1D[1] += rayUnitStepSize.Y()
			}

			if 0 <= mapCheck.X && mapCheck.X < g.W && 0 <= mapCheck.Y && mapCheck.Y < g.H {
				if g.Field[mapCheck.Y][mapCheck.X].IsWall {
					tileFound = true
				}
			}

			if tileFound || distance > PlayerMaxViewDistance {
				break
			}
		}

		g.Player.RayWallDistances = append(g.Player.RayWallDistances, math.Min(distance, PlayerMaxViewDistance))

		if !lastCell.Eq(mapCheck) {
			//стена/промежуток изменился
			//lastCell
		}
		//lastWallEdgeDistance = distance

		//Луч финиша
		a := rayDir.X()*rayDir.X() + rayDir.Y()*rayDir.Y()
		b := 2 * (rayDir.X()*(g.Player.X()-g.Player.Target.X()) + rayDir.Y()*(g.Player.Y()-g.Player.Target.Y()))
		c := math.Pow(g.Player.X()-g.Player.Target.X(), 2) + math.Pow(g.Player.Y()-g.Player.Target.Y(), 2) - TargetRadius*TargetRadius
		D := b*b - 4*a*c
		if D > 0 {
			t1 := (-b + math.Sqrt(D)) / (2 * a)
			t2 := (-b - math.Sqrt(D)) / (2 * a)
			g.Player.RayTargetDistances = append(g.Player.RayTargetDistances, math.Min(t1, t2))
		} else {
			g.Player.RayTargetDistances = append(g.Player.RayTargetDistances, -1)
		}
	}

	return nil
}

func (g *Game) Draw(screen *ebiten.Image) {
	//-----От первого лица-----
	povImage := ebiten.NewImageFromImage(screen)
	povImage.Fill(color.White)

	columnW := WindowWidth / RaysNumber
	for i := 0; i < len(g.Player.RayWallDistances); i++ {
		wallDistance := g.Player.RayWallDistances[i]
		rgb := uint8(255 * wallDistance / PlayerMaxViewDistance)
		columnH := int(float64(WindowHeight) / wallDistance)
		columnColor := color.RGBA{R: rgb, G: rgb, B: rgb, A: 255}

		beaconDistance := g.Player.RayTargetDistances[i]

		if wallDistance >= beaconDistance {
			ebitenVector.DrawFilledRect(povImage, float32(i*columnW), float32((WindowHeight-columnH)/2),
				float32(columnW), float32(columnH), columnColor, false)

			if beaconDistance > 0 {
				ebitenVector.DrawFilledRect(povImage, float32(i*columnW), 0,
					float32(columnW), float32(WindowHeight), FinishColor, false)
			}
		} else {
			if beaconDistance > 0 {
				ebitenVector.DrawFilledRect(povImage, float32(i*columnW), 0,
					float32(columnW), float32(WindowHeight), FinishColor, false)
			}

			ebitenVector.DrawFilledRect(povImage, float32(i*columnW), float32((WindowHeight-columnH)/2),
				float32(columnW), float32(columnH), columnColor, false)
		}

	}

	//if tileFound {
	//	intersectionColor := color.RGBA{B: 255, R: 86, A: 255}
	//	mapIntersectionVector := g.Player.Vector.Add(rayDir.Scale(distance))
	//	ebitenVector.DrawFilledCircle(
	//		mapImage, float32(mapIntersectionVector.X()*MapCellSize), float32(mapIntersectionVector.Y()*MapCellSize),
	//		5, intersectionColor, false)
	//}

	//-----Карта-----
	if RenderMap {
		//Поле
		MapCellSize := int(math.Min(float64(WindowWidth)/float64(g.W), float64(WindowHeight)/float64(g.H)))
		mapImage := ebiten.NewImage(MapCellSize*g.W, MapCellSize*g.H)
		mapImage.Fill(color.White)

		for y, lineTile := range g.Field {
			for x, tile := range lineTile {
				if tile.IsWall {
					ebitenVector.DrawFilledRect(mapImage, float32(x*MapCellSize), float32(y*MapCellSize),
						float32(MapCellSize), float32(MapCellSize), color.Black, false)
				}
			}
		}

		//Цель
		mapTargetVector := g.Player.Target.Scale(float64(MapCellSize))
		ebitenVector.DrawFilledCircle(mapImage, float32(mapTargetVector.X()), float32(mapTargetVector.Y()),
			float32(MapCellSize)/2, FinishColor, false)

		//Игрок
		if DEBUG {
			for _, collisionTile := range g.Player.CollisionsTiles {
				ebitenVector.DrawFilledRect(mapImage, float32(collisionTile.X*MapCellSize), float32(collisionTile.Y*MapCellSize),
					float32(MapCellSize), float32(MapCellSize), DebugCollisionWallColor, false)
			}

			for _, point := range g.Player.CollisionsPoints {
				ebitenVector.DrawFilledCircle(mapImage, float32(point.X())*float32(MapCellSize), float32(point.Y())*float32(MapCellSize),
					2, DebugCollisionPointColor, false)
			}
		}

		mapPlayerVector := g.Player.Scale(float64(MapCellSize))
		ebitenVector.DrawFilledCircle(mapImage, float32(mapPlayerVector.X()), float32(mapPlayerVector.Y()),
			float32(MapCellSize)/2, PlayerColor, false)

		//Направление взгляда игрока
		endOfSight := mapPlayerVector.Add(g.Player.Angle.Scale(float64(MapCellSize)))
		ebitenVector.StrokeLine(mapImage, float32(mapPlayerVector.X()), float32(mapPlayerVector.Y()),
			float32(endOfSight.X()), float32(endOfSight.Y()), 2, SightColor, false)

		op := &ebiten.DrawImageOptions{}
		op.GeoM.Translate(
			float64(WindowWidth-mapImage.Bounds().Dx())/2.0,
			float64(WindowHeight-mapImage.Bounds().Dy())/2.0)
		povImage.DrawImage(mapImage, op)
	}

	b := &ebiten.DrawImageOptions{}
	b.GeoM.Scale(float64(screen.Bounds().Dx())/float64(WindowWidth), float64(screen.Bounds().Dy())/float64(WindowHeight))
	screen.DrawImage(povImage, b)

}

func (g *Game) Layout(outsideWidth, outsideHeight int) (screenWidth, screenHeight int) {
	return outsideWidth, outsideHeight
}

type Config struct {
	WindowHeight          int     `json:"WindowHeight"`
	WindowWidth           int     `json:"WindowWidth"`
	MazeHeight            int     `json:"MazeHeight"`
	MazeWight             int     `json:"MazeWight"`
	PlayerFov             int     `json:"PlayerFov"`
	PlayerStepSize        float64 `json:"PlayerStepSize"`
	PlayerRunSize         float64 `json:"PlayerRunSize"`
	PlayerMaxViewDistance float64 `json:"PlayerMaxViewDistance"`
	MouseSensitivity      float64 `json:"MouseSensitivity"`
}

func ReadConfigFile() {
	jsonFile, err := os.Open("config.json")
	if err != nil {
		panic(err)
	}
	defer jsonFile.Close()
	byteValue, _ := io.ReadAll(jsonFile)
	var data Config
	err = json.Unmarshal(byteValue, &data)
	if err != nil {
		panic(err)
	}
	WindowHeight = data.WindowHeight
	WindowWidth = data.WindowWidth
	MazeHeight = data.MazeHeight
	MazeWight = data.MazeWight
	PlayerFov = float64(data.PlayerFov) * math.Pi / 180.0
	PlayerStepSize = data.PlayerStepSize
	PlayerRunSize = data.PlayerRunSize
	PlayerMaxViewDistance = data.PlayerMaxViewDistance
	MouseSensitivity = data.MouseSensitivity / 1000.0
	RaysNumber = data.WindowWidth
	//член
}

func LoadImage(path string) *ebiten.Image {
	dat, err := os.ReadFile(path)
	if err != nil {
		panic(err)
	}
	img, _, err := image.Decode(bytes.NewReader(dat))
	if err != nil {
		panic(err)
	}
	return ebiten.NewImageFromImage(img)
}

func PrepareImages() {
	WallImage = LoadImage("images/wall.jpg")
	FloorImage = LoadImage("images/floor.jpg")
}

func main() {
	PrepareImages()
	ReadConfigFile()
	if !DEBUG {
		ebiten.SetFullscreen(true)
	}
	ebiten.SetWindowSize(WindowWidth, WindowHeight)
	ebiten.SetWindowTitle("Pseudo3D")
	ebiten.SetCursorMode(ebiten.CursorModeCaptured)
	if err := ebiten.RunGame(NewGame(MazeWight, MazeHeight)); err != nil {
		log.Fatal(err)
	}
}
