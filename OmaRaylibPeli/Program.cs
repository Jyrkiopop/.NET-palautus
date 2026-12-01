using System.Numerics;
using Raylib_cs;

enum Cell { Empty, X, O }
enum GameState { Playing, Won, Draw }

class Program
{
    const int CellSize = 200;

    static Cell[,] board = new Cell[3, 3];
    static Cell turn = Cell.X;
    static Cell winner = Cell.Empty;
    static GameState state = GameState.Playing;

    static Texture2D texX, texO;
    static Sound sndPlace, sndWin, sndLose;

    static void Main()
    {
        Raylib.InitWindow(CellSize * 3, CellSize * 3 + 60, "Ristinolla");
        Raylib.InitAudioDevice();
        Raylib.SetTargetFPS(60);

        texX = Raylib.LoadTexture("X.png");
        texO = Raylib.LoadTexture("O.png");
        sndPlace = Raylib.LoadSound("place.wav");
        sndWin = Raylib.LoadSound("win.wav");
        sndLose = Raylib.LoadSound("lose.wav");

        float aiTimer = 0f;

        while (!Raylib.WindowShouldClose())
        {
            if (state == GameState.Playing)
            {
                if (turn == Cell.X)
                {
                    if (Raylib.IsMouseButtonPressed(MouseButton.Left))
                    {
                        HandleClick();
                    }
                }
                else
                {
                    aiTimer += Raylib.GetFrameTime();
                    if (aiTimer > 0.5f)
                    {
                        AiMove();
                        aiTimer = 0f;
                    }
                }
            }
            else if (Raylib.IsKeyPressed(KeyboardKey.R))
            {
                ResetGame();
                aiTimer = 0f;
            }

            Draw();
        }

        Raylib.UnloadTexture(texX);
        Raylib.UnloadTexture(texO);
        Raylib.UnloadSound(sndPlace);
        Raylib.UnloadSound(sndWin);
        Raylib.UnloadSound(sndLose);
        Raylib.CloseAudioDevice();
        Raylib.CloseWindow();
    }

    static void HandleClick()
    {
        Vector2 mouse = Raylib.GetMousePosition();
        for (int r = 0; r != 3; r++)
        {
            for (int c = 0; c != 3; c++)
            {
                Rectangle rect = new Rectangle(c * CellSize, r * CellSize, CellSize, CellSize);
                if (Raylib.CheckCollisionPointRec(mouse, rect) && board[r, c] == Cell.Empty)
                {
                    PlaceMark(r, c, Cell.X);
                    return;
                }
            }
        }
    }

    static void AiMove()
    {
        int[] rows = new int[9];
        int[] cols = new int[9];
        int count = 0;

        for (int r = 0; r != 3; r++)
        {
            for (int c = 0; c != 3; c++)
            {
                if (board[r, c] == Cell.Empty)
                {
                    rows[count] = r;
                    cols[count] = c;
                    count++;
                }
            }
        }

        if (count == 0)
        {
            return;
        }

        int pick = Raylib.GetRandomValue(0, count - 1);
        PlaceMark(rows[pick], cols[pick], Cell.O);
    }

    static void PlaceMark(int r, int c, Cell who)
    {
        board[r, c] = who;

        if (CheckWinner() != Cell.Empty)
        {
            state = GameState.Won;
            winner = who;

            if (who == Cell.X)
            {
                PlaySafe(sndWin);
            }
            else
            {
                PlaySafe(sndLose);
            }
        }
        else if (BoardFull())
        {
            state = GameState.Draw;
            PlaySafe(sndPlace);
        }
        else
        {
            PlaySafe(sndPlace);
            turn = (who == Cell.X) ? Cell.O : Cell.X;
        }
    }

    static Cell CheckWinner()
    {
        for (int i = 0; i != 3; i++)
        {
            if (board[i, 0] != Cell.Empty && board[i, 0] == board[i, 1] && board[i, 1] == board[i, 2])
            {
                return board[i, 0];
            }
            if (board[0, i] != Cell.Empty && board[0, i] == board[1, i] && board[1, i] == board[2, i])
            {
                return board[0, i];
            }
        }

        if (board[1, 1] != Cell.Empty &&
            ((board[0, 0] == board[1, 1] && board[1, 1] == board[2, 2]) ||
             (board[0, 2] == board[1, 1] && board[1, 1] == board[2, 0])))
        {
            return board[1, 1];
        }

        return Cell.Empty;
    }

    static bool BoardFull()
    {
        foreach (Cell cell in board)
        {
            if (cell == Cell.Empty)
            {
                return false;
            }
        }
        return true;
    }

    static void ResetGame()
    {
        Raylib.StopSound(sndWin);
        Raylib.StopSound(sndLose);

        board = new Cell[3, 3];
        turn = Cell.X;
        winner = Cell.Empty;
        state = GameState.Playing;
    }

    static void PlaySafe(Sound snd)
    {
        if (snd.FrameCount > 0)
        {
            Raylib.PlaySound(snd);
        }
    }

    static void DrawMark(int r, int c, Cell who)
    {
        Texture2D tex = (who == Cell.X) ? texX : texO;

        if (tex.Id != 0)
        {
            Rectangle src = new Rectangle(0, 0, tex.Width, tex.Height);
            Rectangle dst = new Rectangle(c * CellSize + 20, r * CellSize + 20, CellSize - 40, CellSize - 40);
            Raylib.DrawTexturePro(tex, src, dst, Vector2.Zero, 0f, Color.White);
        }
        else
        {
            string letter = (who == Cell.X) ? "X" : "O";
            Raylib.DrawText(letter, c * CellSize + 70, r * CellSize + 40, 120, Color.Black);
        }
    }

    static void Draw()
    {
        Raylib.BeginDrawing();
        Raylib.ClearBackground(Color.RayWhite);

        for (int i = 1; i != 3; i++)
        {
            Raylib.DrawLine(i * CellSize, 0, i * CellSize, 3 * CellSize, Color.Black);
            Raylib.DrawLine(0, i * CellSize, 3 * CellSize, i * CellSize, Color.Black);
        }

        for (int r = 0; r != 3; r++)
        {
            for (int c = 0; c != 3; c++)
            {
                if (board[r, c] != Cell.Empty)
                {
                    DrawMark(r, c, board[r, c]);
                }
            }
        }

        string msg = "Sinun vuoro";
        if (state == GameState.Playing && turn == Cell.O)
        {
            msg = "Tietokone miettii...";
        }
        if (state == GameState.Won)
        {
            msg = winner == Cell.X ? "Voitit! (R = uusi peli)" : "Tietokone voitti (R = uusi peli)";
        }
        if (state == GameState.Draw)
        {
            msg = "Tasapeli (R = uusi peli)";
        }

        Raylib.DrawText(msg, 20, CellSize * 3 + 18, 24, Color.DarkGray);
        Raylib.EndDrawing();
    }
}