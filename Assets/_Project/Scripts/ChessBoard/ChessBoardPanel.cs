using System;
using System.Collections.Generic;
using DongHwa.MainField;
using UnityEngine;
using UnityEngine.UI;

namespace DongHwa.ChessBoard
{
    // 일일 체스판: 하루 5번, 기물을 뽑고(첫 이동은 퀸 확정) 그 이동 범위 안에서 칸을 골라 던전에 입장한다.
    // 칸 배치·이동 횟수·위치는 날짜가 바뀌면 초기화된다. 열려 있는 동안 메인 필드는 멈춘다.
    // shortcut: 특수 던전이 아직 없어 칸에 도착하면 보상을 바로 준다, 던전이 생기면 입장으로 교체.
    // shortcut: 날짜는 기기 시계 기준이라 시계를 바꾸면 초기화된다, 서버가 생기면 서버 시간으로 교체.
    public class ChessBoardPanel : MonoBehaviour
    {
        [SerializeField] MainFieldGame game;
        [SerializeField] GameObject panel;
        [SerializeField] Text openButtonLabel;
        [Tooltip("index = row * 8 + col, row 0이 아래")]
        [SerializeField] Button[] cells = new Button[ChessRules.Size * ChessRules.Size];
        [SerializeField] Text[] cellLabels = new Text[ChessRules.Size * ChessRules.Size];
        [SerializeField] Text infoText;
        [SerializeField] Button drawButton;
        [SerializeField] Text drawLabel;

        static readonly Dictionary<Tile, (Color color, string label)> Look = new()
        {
            [Tile.Empty] = (new Color(0.25f, 0.25f, 0.25f), ""),
            [Tile.Gold] = (new Color(0.85f, 0.7f, 0.2f), "GOLD"),
            [Tile.CharacterTicket] = (new Color(0.9f, 0.4f, 0.6f), "CHAR"),
            [Tile.RelicTicket] = (new Color(0.6f, 0.35f, 0.85f), "RELIC"),
            [Tile.CardTicket] = (new Color(0.3f, 0.55f, 0.95f), "CARD"),
        };

        Tile[] tiles;
        List<Vector2Int> targets = new();
        string lastReward = "";

        SaveData Data => game.Data;
        Vector2Int Pos => new(Data.chessCol, Data.chessRow);
        int MovesLeft => ChessRules.MovesPerDay - Data.chessMovesUsed;
        bool HasPiece => Data.chessPiece >= 0;

        void Update()
        {
            ResetIfNewDay();
            openButtonLabel.text = $"BOARD {MovesLeft}/{ChessRules.MovesPerDay}";
        }

        void OnDisable() => Time.timeScale = 1; // 열린 채로 씬이 바뀌어도 멈춘 상태로 남지 않게

        // ---- 버튼 (onClick에 연결) ----

        public void Open()
        {
            ResetIfNewDay();
            lastReward = "";
            panel.SetActive(true);
            Time.timeScale = 0;
            Refresh();
        }

        public void Close()
        {
            panel.SetActive(false);
            Time.timeScale = 1;
        }

        public void DrawPiece()
        {
            if (HasPiece || MovesLeft <= 0) return;
            // 하루 첫 이동은 퀸 확정. 이동할 칸이 없는 기물(맨 윗줄의 폰)이 나오면 다시 뽑는다.
            var piece = Data.chessMovesUsed == 0 ? Piece.Queen : ChessRules.Draw(UnityEngine.Random.value);
            while (ChessRules.Moves(piece, Pos).Count == 0) piece = ChessRules.Draw(UnityEngine.Random.value);
            Data.chessPiece = (int)piece;
            game.Persist();
            Refresh();
        }

        public void SelectCell(int index)
        {
            var to = new Vector2Int(index % ChessRules.Size, index / ChessRules.Size);
            if (!HasPiece || !targets.Contains(to)) return;

            Data.chessCol = to.x;
            Data.chessRow = to.y;
            Data.chessPiece = -1;
            Data.chessMovesUsed++;
            lastReward = Reward(tiles[index]);
            game.Persist();
            Refresh();
        }

        // ---- 내부 ----

        string Reward(Tile tile)
        {
            switch (tile)
            {
                case Tile.Gold:
                    double gold = GrowthRules.GoldPerKill(Mathf.Max(0, game.BestClearedStage)) * 100;
                    Data.gold += gold;
                    return $"+{GrowthRules.Format(gold)} GOLD";
                case Tile.CharacterTicket: Data.characterTickets++; return "+1 CHARACTER TICKET";
                case Tile.RelicTicket: Data.relicTickets++; return "+1 RELIC TICKET";
                case Tile.CardTicket: Data.cardTickets++; return "+1 CARD TICKET";
                default: return "EMPTY";
            }
        }

        void ResetIfNewDay()
        {
            var today = DateTime.Now.ToString("yyyyMMdd");
            if (tiles != null && Data.chessDay == today) return;
            if (Data.chessDay != today)
            {
                Data.chessDay = today;
                Data.chessMovesUsed = 0;
                Data.chessCol = ChessRules.Start.x;
                Data.chessRow = ChessRules.Start.y;
                Data.chessPiece = -1;
            }
            tiles = ChessRules.Layout(int.Parse(today));
            if (panel.activeSelf) Refresh(); // 열어 둔 채 자정이 지난 경우
        }

        void Refresh()
        {
            targets = HasPiece ? ChessRules.Moves((Piece)Data.chessPiece, Pos) : new List<Vector2Int>();

            for (int i = 0; i < cells.Length; i++)
            {
                var p = new Vector2Int(i % ChessRules.Size, i / ChessRules.Size);
                var (color, label) = Look[tiles[i]];
                bool here = p == Pos, target = targets.Contains(p);
                // 기물을 뽑았으면 갈 수 없는 칸은 어둡게
                if (HasPiece && !target && !here) color *= 0.35f;
                color.a = 1;
                cells[i].targetGraphic.color = here ? Color.white : color;
                cells[i].interactable = target;
                cellLabels[i].text = here ? "YOU" : target ? $"> {label}" : label;
                cellLabels[i].color = here ? Color.black : Color.white;
            }

            drawButton.interactable = !HasPiece && MovesLeft > 0;
            drawLabel.text = MovesLeft <= 0 ? "DONE TODAY"
                : HasPiece ? ((Piece)Data.chessPiece).ToString().ToUpper()
                : Data.chessMovesUsed == 0 ? "QUEEN (FIRST)" : "DRAW PIECE";

            infoText.text =
                $"MOVES  {MovesLeft}/{ChessRules.MovesPerDay}\n" +
                (HasPiece ? $"Pick a square for the {(Piece)Data.chessPiece}\n" : "\n") +
                $"{lastReward}\n\n" +
                $"CHAR  {Data.characterTickets}\nRELIC {Data.relicTickets}\nCARD  {Data.cardTickets}\n" +
                $"GOLD  {GrowthRules.Format(Data.gold)}";
        }
    }
}
