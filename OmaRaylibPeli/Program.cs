using System.Collections.Generic;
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
    static Sound sndPlace, sndWin;

    static void Main()
    {
        Raylib.InitWindow(CellSize * 3, CellSize * 3 + 60, "Ristinolla");
        Raylib.InitAudioDevice();
        Raylib.SetTargetFPS(60);

        // Jos tiedostoa ei löydy, lataus epäonnistuu hiljaa ja peli käyttää varaversioita
        texX = Raylib.LoadTexture("x.png");
        texO = Raylib.LoadTexture("o.png");
        sndPlace = Raylib.LoadSound("place.wav");
        sndWin = Raylib.LoadSound("win.wav");

        float aiTimer = 0f;

        while (!Raylib.WindowShouldClose())
        {
            // ---------- Päivitys ----------
            if (state == GameState.Playing)
            {
                if (turn == Cell.X)
                {
                    if (Raylib.IsMouseButtonPressed(MouseButton.Left))
                        HandleClick();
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
            }

            // ---------- Piirto ----------
            Draw();
        }

        Raylib.UnloadTexture(texX);
        Raylib.UnloadTexture(texO);
        Raylib.UnloadSound(sndPlace);
        Raylib.UnloadSound(sndWin);
        Raylib.CloseAudioDevice();
        Raylib.CloseWindow();
    }

    // Pelaajan klikkaus: etsitään ruutu, jonka päällä hiiri on
    static void HandleClick()
    {
        Vector2 mouse = Raylib.GetMousePosition();
        for (int r = 0; r < 3; r++)
        {
            for (int c = 0; c < 3; c++)
            {
                var rect = new Rectangle(c * CellSize, r * CellSize, CellSize, CellSize);
                if (Raylib.CheckCollisionPointRec(mouse, rect) && board[r, c] == Cell.Empty)
                {
                    PlaceMark(r, c, Cell.X);
                    return;
                }
            }
        }
    }

    // Tietokone valitsee satunnaisen tyhjän ruudun
    static void AiMove()
    {
        var empty = new List<(int r, int c)>();
        for (int r = 0; r < 3; r++)
            for (int c = 0; c < 3; c++)
                if (board[r, c] == Cell.Empty) empty.Add((r, c));

        var pick = empty[Raylib.GetRandomValue(0, empty.Count - 1)];
        PlaceMark(pick.r, pick.c, Cell.O);
    }

    // Kaikki siirrot kulkevat tämän kautta, joten voiton tarkistus on vain yhdessä paikassa
    static void PlaceMark(int r, int c, Cell who)
    {
        board[r, c] = who;
        PlaySafe(sndPlace);

        if (CheckWinner() != Cell.Empty)
        {
            state = GameState.Won;
            winner = who;
            PlaySafe(sndWin);
        }
        else if (BoardFull())
        {
            state = GameState.Draw;
        }
        else
        {
            turn = (who == Cell.X) ? Cell.O : Cell.X;
        }
    }

    static Cell CheckWinner()
    {
        for (int i = 0; i < 3; i++)
        {
            if (board[i, 0] != Cell.Empty && board[i, 0] == board[i, 1] && board[i, 1] == board[i, 2])
                return board[i, 0];   // rivi
            if (board[0, i] != Cell.Empty && board[0, i] == board[1, i] && board[1, i] == board[2, i])
                return board[0, i];   // sarake
        }
        if (board[1, 1] != Cell.Empty &&
            ((board[0, 0] == board[1, 1] && board[1, 1] == board[2, 2]) ||
             (board[0, 2] == board[1, 1] && board[1, 1] == board[2, 0])))
            return board[1, 1];       // vinot
        return Cell.Empty;
    }

    static bool BoardFull()
    {
        foreach (Cell cell in board)
            if (cell == Cell.Empty) return false;
        return true;
    }

    static void ResetGame()
    {
        board = new Cell[3, 3];
        turn = Cell.X;
        winner = Cell.Empty;
        state = GameState.Playing;
    }

    // Soittaa äänen vain jos se saatiin ladattua
    static void PlaySafe(Sound snd)
    {
        if (snd.FrameCount > 0) Raylib.PlaySound(snd);
    }

    static void DrawMark(Texture2D tex, int r, int c, Cell who)
    {
        // Jos kuvaa ei saatu ladattua, tex.Id on 0. Piirretään silloin kirjain.
        if (tex.Id == 0)
        {
            string letter = who == Cell.X ? "X" : "O";
            Color col = who == Cell.X ? Color.Red : Color.Blue;
            Raylib.DrawText(letter, c * CellSize + 70, r * CellSize + 40, 120, col);
            return;
        }

        var src = new Rectangle(0, 0, tex.Width, tex.Height);
        var dst = new Rectangle(c * CellSize + 20, r * CellSize + 20, CellSize - 40, CellSize - 40);
        Raylib.DrawTexturePro(tex, src, dst, Vector2.Zero, 0f, Color.White);
    }

    static void Draw()
    {
        Raylib.BeginDrawing();
        Raylib.ClearBackground(Color.RayWhite);

        // Ruudukon viivat
        for (int i = 1; i < 3; i++)
        {
            Raylib.DrawLine(i * CellSize, 0, i * CellSize, 3 * CellSize, Color.Black);
            Raylib.DrawLine(0, i * CellSize, 3 * CellSize, i * CellSize, Color.Black);
        }

        // Merkit
        for (int r = 0; r < 3; r++)
        {
            for (int c = 0; c < 3; c++)
            {
                if (board[r, c] == Cell.X) DrawMark(texX, r, c, Cell.X);
                if (board[r, c] == Cell.O) DrawMark(texO, r, c, Cell.O);
            }
        }

        // Tilaviesti
        string msg = "Sinun vuoro";
        if (state == GameState.Playing && turn == Cell.O) msg = "Tietokone miettii...";
        if (state == GameState.Won)
            msg = winner == Cell.X ? "Voitit! (R = uusi peli)" : "Tietokone voitti (R = uusi peli)";
        if (state == GameState.Draw) msg = "Tasapeli (R = uusi peli)";

        Raylib.DrawText(msg, 20, CellSize * 3 + 18, 24, Color.DarkGray);
        Raylib.EndDrawing();
    }
}