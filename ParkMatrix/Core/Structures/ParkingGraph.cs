using System;
using ParkMatrix.Core.Models;

namespace ParkMatrix.Core.Structures
{
    // Komşuluk listesi için bağlı liste düğümü
    public class EdgeNode
    {
        public int TargetVertex;
        public int Weight;
        public EdgeNode Next;

        public EdgeNode(int targetVertex, int weight)
        {
            TargetVertex = targetVertex;
            Weight = weight;
            Next = null;
        }
    }

    // Harita üzerindeki (Satır, Sütun) koordinat noktası
    public struct GridPoint
    {
        public int Row;
        public int Col;

        public GridPoint(int row, int col)
        {
            Row = row;
            Col = col;
        }
    }

    // A* algoritması için sıfırdan yazılmış Min-Heap (Öncelik Kuyruğu)
    public class CustomMinHeap
    {
        private int[] vertices;
        private int[] fScores;
        private int size;

        public int Count => size;

        public CustomMinHeap(int capacity)
        {
            vertices = new int[capacity * 4];
            fScores = new int[capacity * 4];
            size = 0;
        }

        public void Push(int vertex, int fScore)
        {
            int i = size++;
            vertices[i] = vertex;
            fScores[i] = fScore;

            while (i > 0)
            {
                int parent = (i - 1) / 2;
                if (fScores[parent] <= fScores[i]) break;

                Swap(i, parent);
                i = parent;
            }
        }

        public int PopMin()
        {
            int minVertex = vertices[0];
            size--;
            vertices[0] = vertices[size];
            fScores[0] = fScores[size];

            int i = 0;
            while (true)
            {
                int left = 2 * i + 1;
                int right = 2 * i + 2;
                int smallest = i;

                if (left < size && fScores[left] < fScores[smallest]) smallest = left;
                if (right < size && fScores[right] < fScores[smallest]) smallest = right;

                if (smallest == i) break;
                Swap(i, smallest);
                i = smallest;
            }

            return minVertex;
        }

        private void Swap(int a, int b)
        {
            int tempV = vertices[a];
            vertices[a] = vertices[b];
            vertices[b] = tempV;

            int tempF = fScores[a];
            fScores[a] = fScores[b];
            fScores[b] = tempF;
        }
    }

    public class ParkingGraph
    {
        private readonly int rows;
        private readonly int cols;
        private readonly int totalVertices;
        private readonly EdgeNode[] adjacencyList;
        private readonly char[,] grid;

        public ParkingGraph(char[,] mapGrid, int rows, int cols)
        {
            this.grid = mapGrid;
            this.rows = rows;
            this.cols = cols;
            this.totalVertices = rows * cols;
            this.adjacencyList = new EdgeNode[totalVertices];

            BuildGraphFromMatrix();
        }

        public int ToVertexId(int r, int c) => r * cols + c;
        public GridPoint ToGridPoint(int id) => new GridPoint(id / cols, id % cols);

        private void AddEdge(int u, int v, int weight)
        {
            EdgeNode newNode = new EdgeNode(v, weight);
            newNode.Next = adjacencyList[u];
            adjacencyList[u] = newNode;
        }

        // 2D Matrisi Komşuluk Listeli Grafa dönüştürür
        private void BuildGraphFromMatrix()
        {
            int[] dRow = { -1, 1, 0, 0 };
            int[] dCol = { 0, 0, -1, 1 };

            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    // Duvarlardan (W) kenar çıkışı olmaz
                    if (grid[r, c] == 'W') continue;

                    // Park cebinin (P) içinden başka yere geçilmez (sadece varış noktasıdır)
                    if (grid[r, c] == 'P') continue;

                    int u = ToVertexId(r, c);

                    for (int dir = 0; dir < 4; dir++)
                    {
                        int nr = r + dRow[dir];
                        int nc = c + dCol[dir];

                        if (nr >= 0 && nr < rows && nc >= 0 && nc < cols)
                        {
                            char neighborCell = grid[nr, nc];
                            if (neighborCell == 'R' || neighborCell == 'E' || neighborCell == 'P')
                            {
                                int v = ToVertexId(nr, nc);
                                AddEdge(u, v, 1);
                            }
                        }
                    }
                }
            }
        }

        // Manhattan Mesafesi Sezgisel Fonksiyonu (Heuristic h(n))
        private int Heuristic(int v1, int v2)
        {
            GridPoint p1 = ToGridPoint(v1);
            GridPoint p2 = ToGridPoint(v2);
            return Math.Abs(p1.Row - p2.Row) + Math.Abs(p1.Col - p2.Col);
        }

        // Belirli bir park cebine A* ile en kısa yolu bulur
        public GridPoint[] FindShortestPathAStar(GridPoint start, GridPoint goal, out int visitedNodesCount)
        {
            int startId = ToVertexId(start.Row, start.Col);
            int goalId = ToVertexId(goal.Row, goal.Col);

            int[] gScore = new int[totalVertices];
            int[] cameFrom = new int[totalVertices];
            bool[] closedSet = new bool[totalVertices];

            for (int i = 0; i < totalVertices; i++)
            {
                gScore[i] = int.MaxValue;
                cameFrom[i] = -1;
            }

            gScore[startId] = 0;
            CustomMinHeap openSet = new CustomMinHeap(totalVertices);
            openSet.Push(startId, Heuristic(startId, goalId));

            visitedNodesCount = 0;

            while (openSet.Count > 0)
            {
                int current = openSet.PopMin();
                if (closedSet[current]) continue;

                closedSet[current] = true;
                visitedNodesCount++;

                if (current == goalId)
                {
                    return ReconstructPath(cameFrom, current);
                }

                EdgeNode edge = adjacencyList[current];
                while (edge != null)
                {
                    int neighbor = edge.TargetVertex;
                    if (!closedSet[neighbor])
                    {
                        int tentativeG = gScore[current] + edge.Weight;
                        if (tentativeG < gScore[neighbor])
                        {
                            cameFrom[neighbor] = current;
                            gScore[neighbor] = tentativeG;
                            int fScore = tentativeG + Heuristic(neighbor, goalId);
                            openSet.Push(neighbor, fScore);
                        }
                    }
                    edge = edge.Next;
                }
            }

            return null;
        }

        private GridPoint[] ReconstructPath(int[] cameFrom, int current)
        {
            int length = 0;
            int temp = current;
            while (temp != -1)
            {
                length++;
                temp = cameFrom[temp];
            }

            GridPoint[] path = new GridPoint[length];
            temp = current;
            for (int i = length - 1; i >= 0; i--)
            {
                path[i] = ToGridPoint(temp);
                temp = cameFrom[temp];
            }

            return path;
        }
    }
}