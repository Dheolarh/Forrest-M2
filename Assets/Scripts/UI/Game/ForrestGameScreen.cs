using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Forest.UI.Game
{
    [DisallowMultipleComponent]
    public sealed class ForrestGameScreen : MonoBehaviour
    {
        [SerializeField] private UIDocument document;

        private readonly List<GradientSurface> _gradientSurfaces = new(12);
        private bool _avatarArtInitialized;
        private void OnEnable()
        {
            if (document == null) document = GetComponent<UIDocument>();
            var root = document.rootVisualElement;
            ApplyGradients(root);
            if (!_avatarArtInitialized)
            {
                BuildAvatars(root);
                _avatarArtInitialized = true;
            }
            BuildBoard(root.Q<VisualElement>("board"));
            BuildRack(root.Q<VisualElement>("rack"));
        }

        private void OnDisable()
        {
            foreach (var surface in _gradientSurfaces) surface.Dispose();
            _gradientSurfaces.Clear();
        }

        private void ApplyGradients(VisualElement root)
        {
            AddGradient(root.Q<VisualElement>("viewport"), "#6cbff6", "#a6dcfd", 0f);
            AddGradient(root.Q<VisualElement>("phone"), "#1c3f9f", "#1b3a9c", 16f, "#3563d6", 2f);
            AddGradient(root.Q<VisualElement>("gemPill"), "#1d3c9a", "#18307f", 8f, "#3563d6", 2f);
            AddGradient(root.Q<VisualElement>("plusButton"), "#4fdc3c", "#25a01c", 4f, "#1d7d16", 1f);
            AddGradient(root.Q<VisualElement>("bonusButton"), "#173b9e", "#10246f", 8f, "#ffffff", 2f);
            AddGradient(root.Q<VisualElement>("youCard"), "#2b58c9", "#1e3ea3", 10f, "#284fbd", 2f);
            AddGradient(root.Q<VisualElement>("opponentCard"), "#1f3a9a", "#172c80", 10f, "#284fbd", 2f);
            AddGradient(root.Q<VisualElement>("submitButton"), "#5fd84a", "#2c9e22", 8f, "#7ff06b", 2f);
            AddGradient(root.Q<VisualElement>("rack"), "#f5b72a", "#d98a14", 10f, "#ffd067", 2f);
            AddGradient(root.Q<VisualElement>("hintButton"), "#e5a323", "#c47f10", 9f, "#ffcf63", 2f);
            AddGradient(root.Q<VisualElement>("freeButton"), "#e5a323", "#c47f10", 9f, "#ffcf63", 2f);
            AddGradient(root.Q<VisualElement>("swapButton"), "#38b6c9", "#1d89a8", 9f, "#7fe3f0", 2f);
            AddGradient(root.Q<VisualElement>("shuffleButton"), "#38b6c9", "#1d89a8", 9f, "#7fe3f0", 2f);
        }

        private void AddGradient(VisualElement element, string top, string bottom, float radius, string border = null, float borderWidth = 0f)
        {
            var surface = new GradientSurface(element, Color(top), Color(bottom), radius,
                border == null ? UnityEngine.Color.clear : Color(border), borderWidth);
            _gradientSurfaces.Add(surface);
        }

        private static void BuildAvatars(VisualElement root)
        {
            AddAvatarArt(root.Q<VisualElement>("youAvatar"), false);
            AddAvatarArt(root.Q<VisualElement>("opponentAvatar"), true);
            AddGemArt(root.Q<VisualElement>("gem"));
            AddGemArt(root.Q<VisualElement>("hintGem"));
            AddGemArt(root.Q<VisualElement>("swapGem"));
        }

        private static void AddAvatarArt(VisualElement avatar, bool opponent)
        {
            var art = new VisualElement();
            art.AddToClassList("avatar-art");
            art.generateVisualContent += context => DrawAvatar(context, art, opponent);
            avatar.Add(art);
        }

        private static void AddGemArt(VisualElement gem)
        {
            gem.generateVisualContent += context => DrawGem(context, gem);
        }

        private void BuildBoard(VisualElement board)
        {
            var premiums = new string[15, 15];
            AddSymmetric(premiums, 0, 3, "TW");
            AddSymmetric(premiums, 0, 6, "TL");
            AddSymmetric(premiums, 2, 1, "DL");
            AddSymmetric(premiums, 2, 4, "DL");
            AddSymmetric(premiums, 3, 0, "TW");
            AddSymmetric(premiums, 3, 4, "TL");
            AddSymmetric(premiums, 3, 7, "DW");
            AddSymmetric(premiums, 5, 1, "DW");
            AddSymmetric(premiums, 5, 5, "TL");
            AddSymmetric(premiums, 6, 0, "TL");
            AddSymmetric(premiums, 6, 3, "DW");
            AddSymmetric(premiums, 1, 2, "DL");
            AddSymmetric(premiums, 1, 5, "DW");
            AddSymmetric(premiums, 4, 3, "DL");
            AddSymmetric(premiums, 4, 6, "DL");
            AddSymmetric(premiums, 7, 3, "DL");
            AddSymmetric(premiums, 1, 13, "DL");

            var letters = new char[15, 15];
            var values = new string[15, 15];
            SetTile(letters, values, 4, 7, 'T', "1");
            SetTile(letters, values, 5, 7, 'E', "1");
            SetTile(letters, values, 6, 5, 'F', "4");
            SetTile(letters, values, 6, 6, 'U', "1");
            SetTile(letters, values, 6, 7, 'E', "1");
            SetTile(letters, values, 6, 8, 'L', "1");
            SetTile(letters, values, 7, 5, 'A', "1");
            SetTile(letters, values, 7, 7, 'I', "1");
            SetTile(letters, values, 7, 10, 'B', "3");
            SetTile(letters, values, 8, 5, 'D', "2");
            SetTile(letters, values, 8, 7, 'N', "1");
            SetTile(letters, values, 8, 10, 'R', "1");
            SetTile(letters, values, 9, 5, 'E', "");
            SetTile(letters, values, 9, 7, 'G', "2");
            SetTile(letters, values, 9, 8, 'A', "1");
            SetTile(letters, values, 9, 9, 'T', "1");
            SetTile(letters, values, 9, 10, 'E', "1");
            SetTile(letters, values, 10, 10, 'D', "2");

            board.Clear();
            for (int row = 0; row < 15; row++)
            {
                var boardRow = new VisualElement();
                boardRow.AddToClassList("board-row");
                for (int column = 0; column < 15; column++)
                {
                    var cell = new VisualElement();
                    cell.AddToClassList("cell");
                    string premium = premiums[row, column];
                    if (!string.IsNullOrEmpty(premium))
                    {
                        cell.AddToClassList(premium);
                        if (letters[row, column] == '\0')
                        {
                            var mark = new Label(premium);
                            mark.AddToClassList("premium-label");
                            cell.Add(mark);
                        }
                    }

                    if (letters[row, column] != '\0') AddTile(cell, letters[row, column], values[row, column]);
                    boardRow.Add(cell);
                }
                board.Add(boardRow);
            }
        }

        private void AddTile(VisualElement cell, char letter, string value)
        {
            var tile = new VisualElement();
            tile.AddToClassList("tile");
            AddGradient(tile, "#ffc84a", "#f2961c", 5f, "#ffe597", 1f);
            var label = new Label(letter.ToString());
            label.AddToClassList("tile-letter");
            tile.Add(label);
            if (!string.IsNullOrEmpty(value))
            {
                var score = new Label(value);
                score.AddToClassList("tile-value");
                tile.Add(score);
            }
            cell.Add(tile);
        }

        private void BuildRack(VisualElement rack)
        {
            rack.Clear();
            AddRackTile(rack, "R", "1");
            AddRackTile(rack, "T", "1");
            AddRackGap(rack);
            AddRackTile(rack, "N", "2");
            AddRackGap(rack);
            AddRackGap(rack);
            AddRackTile(rack, "V", "5");
        }

        private void AddRackTile(VisualElement rack, string letter, string value)
        {
            var tile = new VisualElement();
            tile.AddToClassList("rack-tile");
            AddGradient(tile, "#ffc84a", "#f2961c", 7f, "#ffe597", 1f);
            var label = new Label(letter);
            label.AddToClassList("rack-letter");
            var score = new Label(value);
            score.AddToClassList("rack-value");
            tile.Add(label);
            tile.Add(score);
            rack.Add(tile);
        }

        private static void AddRackGap(VisualElement rack)
        {
            var gap = new VisualElement();
            gap.AddToClassList("rack-empty");
            rack.Add(gap);
        }

        private static void AddSymmetric(string[,] premiums, int row, int column, string value)
        {
            premiums[row, column] = value;
            premiums[14 - row, column] = value;
            premiums[row, 14 - column] = value;
            premiums[14 - row, 14 - column] = value;
        }

        private static void SetTile(char[,] letters, string[,] values, int row, int column, char letter, string value)
        {
            letters[row, column] = letter;
            values[row, column] = value;
        }

        private static void DrawGem(MeshGenerationContext context, VisualElement element)
        {
            var painter = context.painter2D;
            Rect rect = element.contentRect;
            float middle = rect.width * 0.5f;
            painter.fillColor = new Color(0.85f, 0.25f, 0.82f);
            painter.BeginPath();
            painter.MoveTo(new Vector2(middle, 1));
            painter.LineTo(new Vector2(rect.width - 1, rect.height * 0.32f));
            painter.LineTo(new Vector2(middle, rect.height - 1));
            painter.LineTo(new Vector2(1, rect.height * 0.32f));
            painter.ClosePath();
            painter.Fill();
            painter.fillColor = new Color(0.97f, 0.55f, 0.93f);
            painter.BeginPath();
            painter.MoveTo(new Vector2(middle, 1));
            painter.LineTo(new Vector2(rect.width - 1, rect.height * 0.32f));
            painter.LineTo(new Vector2(middle, rect.height * 0.44f));
            painter.LineTo(new Vector2(1, rect.height * 0.32f));
            painter.ClosePath();
            painter.Fill();
        }

        private static void DrawAvatar(MeshGenerationContext context, VisualElement element, bool opponent)
        {
            Rect rect = element.contentRect;
            float cx = rect.width * 0.5f;
            float cy = rect.height * 0.5f;
            var painter = context.painter2D;
            painter.fillColor = opponent ? new Color(0.95f, 0.76f, 0.29f) : new Color(0.17f, 0.34f, 0.79f);
            Ellipse(painter, cx, cy, rect.width * 0.5f, rect.height * 0.5f);
            painter.Fill();
            painter.fillColor = opponent ? new Color(0.32f, 0.22f, 0.16f) : new Color(0.22f, 0.12f, 0.08f);
            Ellipse(painter, cx, cy + 1, rect.width * 0.34f, rect.height * 0.39f);
            painter.Fill();
            painter.fillColor = opponent ? new Color(0.30f, 0.25f, 0.20f) : new Color(0.95f, 0.69f, 0.23f);
            DrawBody(painter, cx, rect.height);
            painter.Fill();
            painter.fillColor = new Color(0.95f, 0.78f, 0.63f);
            Ellipse(painter, cx, cy + 2, rect.width * 0.23f, rect.height * 0.28f);
            painter.Fill();
            painter.fillColor = opponent ? new Color(0.37f, 0.25f, 0.17f) : new Color(0.22f, 0.12f, 0.08f);
            DrawHair(painter, cx, cy, rect.width, opponent);
            painter.Fill();
            painter.fillColor = new Color(0.16f, 0.12f, 0.10f);
            Ellipse(painter, cx - rect.width * 0.09f, cy + rect.height * 0.06f, 1.2f, 1.4f);
            painter.Fill();
            Ellipse(painter, cx + rect.width * 0.09f, cy + rect.height * 0.06f, 1.2f, 1.4f);
            painter.Fill();
            painter.strokeColor = new Color(0.64f, 0.28f, 0.22f);
            painter.lineWidth = 1.5f;
            painter.BeginPath();
            painter.MoveTo(new Vector2(cx - 3, cy + 8));
            painter.QuadraticCurveTo(new Vector2(cx, cy + 11), new Vector2(cx + 3, cy + 8));
            painter.Stroke();
        }

        private static void DrawBody(Painter2D painter, float cx, float height)
        {
            painter.BeginPath();
            painter.MoveTo(new Vector2(cx - 17, height));
            painter.BezierCurveTo(new Vector2(cx - 15, height - 16), new Vector2(cx - 8, height - 18), new Vector2(cx, height - 18));
            painter.BezierCurveTo(new Vector2(cx + 8, height - 18), new Vector2(cx + 15, height - 16), new Vector2(cx + 17, height));
            painter.ClosePath();
        }

        private static void DrawHair(Painter2D painter, float cx, float cy, float width, bool opponent)
        {
            painter.BeginPath();
            painter.MoveTo(new Vector2(cx - width * 0.26f, cy - 1));
            painter.BezierCurveTo(new Vector2(cx - width * 0.32f, cy - width * 0.43f), new Vector2(cx + width * 0.16f, cy - width * 0.48f), new Vector2(cx + width * 0.27f, cy - 2));
            painter.BezierCurveTo(new Vector2(cx + width * 0.08f, cy - width * 0.17f), new Vector2(cx - width * 0.05f, cy - width * 0.28f), new Vector2(cx - width * 0.25f, cy - width * 0.06f));
            if (opponent) painter.LineTo(new Vector2(cx + width * 0.28f, cy - width * 0.07f));
            painter.ClosePath();
        }

        private static void Ellipse(Painter2D painter, float cx, float cy, float rx, float ry)
        {
            const float k = 0.5522848f;
            painter.BeginPath();
            painter.MoveTo(new Vector2(cx + rx, cy));
            painter.BezierCurveTo(new Vector2(cx + rx, cy + ry * k), new Vector2(cx + rx * k, cy + ry), new Vector2(cx, cy + ry));
            painter.BezierCurveTo(new Vector2(cx - rx * k, cy + ry), new Vector2(cx - rx, cy + ry * k), new Vector2(cx - rx, cy));
            painter.BezierCurveTo(new Vector2(cx - rx, cy - ry * k), new Vector2(cx - rx * k, cy - ry), new Vector2(cx, cy - ry));
            painter.BezierCurveTo(new Vector2(cx + rx * k, cy - ry), new Vector2(cx + rx, cy - ry * k), new Vector2(cx + rx, cy));
            painter.ClosePath();
        }

        private static Color Color(string hex)
        {
            UnityEngine.ColorUtility.TryParseHtmlString(hex, out var color);
            return color;
        }

        private sealed class GradientSurface
        {
            private readonly VisualElement _element;
            private readonly Color _top;
            private readonly Color _bottom;
            private readonly Color _border;
            private readonly float _radius;
            private readonly float _borderWidth;
            private FillGradient _gradient;
            private bool _ready;

            public GradientSurface(VisualElement element, Color top, Color bottom, float radius, Color border, float borderWidth)
            {
                _element = element;
                _top = top;
                _bottom = bottom;
                _border = border;
                _radius = radius;
                _borderWidth = borderWidth;
                _element.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
                _element.generateVisualContent += OnGenerateVisualContent;
            }

            public void Dispose()
            {
                _element.UnregisterCallback<GeometryChangedEvent>(OnGeometryChanged);
                _element.generateVisualContent -= OnGenerateVisualContent;
            }

            private void OnGeometryChanged(GeometryChangedEvent evt)
            {
                Rect rect = _element.contentRect;
                if (rect.width < 1f || rect.height < 1f) return;
                _gradient = FillGradient.MakeLinearGradient(_top, _bottom, Vector2.zero, new Vector2(0f, rect.height), AddressMode.Clamp);
                _ready = true;
                _element.MarkDirtyRepaint();
            }

            private void OnGenerateVisualContent(MeshGenerationContext context)
            {
                Rect rect = _element.contentRect;
                if (!_ready || rect.width < 1f || rect.height < 1f) return;
                Painter2D painter = context.painter2D;
                painter.fillGradient = _gradient;
                TraceRoundedRect(painter, 0f, 0f, rect.width, rect.height, _radius);
                painter.Fill();
                if (_borderWidth <= 0f) return;
                painter.strokeColor = _border;
                painter.lineWidth = _borderWidth;
                TraceRoundedRect(painter, _borderWidth * 0.5f, _borderWidth * 0.5f,
                    rect.width - _borderWidth, rect.height - _borderWidth, Mathf.Max(0f, _radius - _borderWidth * 0.5f));
                painter.Stroke();
            }

            private static void TraceRoundedRect(Painter2D painter, float x, float y, float width, float height, float radius)
            {
                float r = Mathf.Min(radius, Mathf.Min(width, height) * 0.5f);
                painter.BeginPath();
                painter.MoveTo(new Vector2(x + r, y));
                painter.LineTo(new Vector2(x + width - r, y));
                painter.ArcTo(new Vector2(x + width, y), new Vector2(x + width, y + r), r);
                painter.LineTo(new Vector2(x + width, y + height - r));
                painter.ArcTo(new Vector2(x + width, y + height), new Vector2(x + width - r, y + height), r);
                painter.LineTo(new Vector2(x + r, y + height));
                painter.ArcTo(new Vector2(x, y + height), new Vector2(x, y + height - r), r);
                painter.LineTo(new Vector2(x, y + r));
                painter.ArcTo(new Vector2(x, y), new Vector2(x + r, y), r);
                painter.ClosePath();
            }
        }
    }
}
