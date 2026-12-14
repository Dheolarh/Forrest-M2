using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Forest.ReferenceViewer
{
    public sealed class ReferenceViewerWindow : EditorWindow
    {
        private const float MinZoom = 0.05f;
        private const float MaxZoom = 16f;
        private const float FitPadding = 0.94f;
        private const float ZoomStep = 1.2f;
        private const float WheelZoomSensitivity = 1.12f;
        private const float WheelDeltaScale = 3f;
        private VisualElement _viewport;
        private Image _image;
        private Label _info;
        private Button _previousPage;
        private Button _nextPage;
        private Texture2D _texture;
        private PdfiumDocument _pdf;
        [SerializeField]
        private string _lastDirectory;
        [SerializeField]
        private string _path;
        private Vector2 _pan;
        private Vector2 _pointerDown;
        private Vector2 _panOnPointerDown;
        private float _zoom = 1f;
        private float _fitScale = 1f;
        [SerializeField]
        private int _page;
        private bool _hasContent;

        [MenuItem("Window/Reference Viewer/Open %#r")]
        public static void Open()
        {
            var window = GetWindow<ReferenceViewerWindow>("Reference Viewer");
            window.minSize = new Vector2(320, 240);
            window.Show();
        }

        public static void ExportPackage()
        {
            string path = EditorUtility.SaveFilePanel("Export Reference Viewer", Directory.GetParent(Application.dataPath)?.FullName, "ReferenceViewer.unitypackage", "unitypackage");
            if (string.IsNullOrEmpty(path)) return;
            AssetDatabase.ExportPackage("Assets/Tools/ReferenceViewer", path, ExportPackageOptions.Recurse | ExportPackageOptions.IncludeDependencies);
            EditorUtility.RevealInFinder(path);
        }

        [MenuItem("Window/Reference Viewer/Export Unity Package")]
        private static void Export() => ExportPackage();

        public void CreateGUI()
        {
            rootVisualElement.Clear();
            rootVisualElement.AddToClassList("reference-viewer-root");
            rootVisualElement.styleSheets.Add(AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/Tools/ReferenceViewer/Editor/ReferenceViewer.uss"));

            var fileBar = new VisualElement();
            fileBar.AddToClassList("reference-viewer-filebar");
            var openButton = new Button(OpenFile) { text = "Open Image / PDF", tooltip = "Open an image or PDF" };
            openButton.AddToClassList("reference-viewer-button");
            openButton.AddToClassList("reference-viewer-open");
            fileBar.Add(openButton);
            _info = new Label("Open an image or PDF to use as a reference.");
            _info.AddToClassList("reference-viewer-info");
            fileBar.Add(_info);
            rootVisualElement.Add(fileBar);

            var controls = new VisualElement();
            controls.AddToClassList("reference-viewer-controls");
            controls.Add(CreateButton("−", () => SetZoom(_zoom / ZoomStep), "Zoom out"));
            controls.Add(CreateButton("Fit", Fit, "Fit image to the window"));
            controls.Add(CreateButton("+", () => SetZoom(_zoom * ZoomStep), "Zoom in"));
            _previousPage = CreateButton("‹ Page", () => ShowPdfPage(_page - 1), "Previous PDF page");
            _nextPage = CreateButton("Page ›", () => ShowPdfPage(_page + 1), "Next PDF page");
            controls.Add(_previousPage);
            controls.Add(_nextPage);
            rootVisualElement.Add(controls);

            _viewport = new VisualElement();
            _viewport.AddToClassList("reference-viewer-viewport");
            _viewport.RegisterCallback<WheelEvent>(OnWheel);
            _viewport.RegisterCallback<GeometryChangedEvent>(OnViewportResize);
            _viewport.AddManipulator(new PanManipulator(OnPanStart, OnPanMove));
            _image = new Image { scaleMode = ScaleMode.StretchToFill, pickingMode = PickingMode.Ignore };
            _image.AddToClassList("reference-viewer-image");
            _viewport.Add(_image);
            rootVisualElement.Add(_viewport);
            RefreshControls();
            EditorApplication.delayCall -= RestoreLastFile;
            EditorApplication.delayCall += RestoreLastFile;
        }

        private static Button CreateButton(string label, Action onClick, string tooltip)
        {
            var button = new Button(onClick) { text = label, tooltip = tooltip };
            button.AddToClassList("reference-viewer-button");
            return button;
        }

        private void OnDisable()
        {
            EditorApplication.delayCall -= RestoreLastFile;
            CloseDocument();
            DestroyTexture();
        }

        private void RestoreLastFile()
        {
            if (_image == null || _texture != null || _pdf != null || string.IsNullOrEmpty(_path) || !File.Exists(_path)) return;
            try
            {
                if (string.Equals(Path.GetExtension(_path), ".pdf", StringComparison.OrdinalIgnoreCase))
                {
                    _pdf = PdfiumDocument.Open(_path);
                    ShowPdfPage(Mathf.Clamp(_page, 0, _pdf.PageCount - 1));
                    return;
                }

                _texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, false);
                if (!ImageConversion.LoadImage(_texture, File.ReadAllBytes(_path), true)) throw new InvalidDataException("Unity could not decode this image.");
                _image.image = _texture;
                _hasContent = true;
                _info.text = Path.GetFileName(_path);
                RefreshControls();
                Fit();
            }
            catch (Exception exception)
            {
                CloseDocument();
                DestroyTexture();
                _hasContent = false;
                _info.text = "Could not restore file.";
                RefreshControls();
                Debug.LogWarning($"Reference Viewer could not restore '{_path}': {exception.Message}");
            }
        }

        private void OpenFile()
        {
            string path = EditorUtility.OpenFilePanelWithFilters("Open Reference", _lastDirectory ?? Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), new[]
            {
                "Images", "png,jpg,jpeg",
                "PDF", "pdf"
            });
            if (string.IsNullOrEmpty(path)) return;

            try
            {
                CloseDocument();
                DestroyTexture();
                _path = path;
                _lastDirectory = Path.GetDirectoryName(path);
                _page = 0;
                _zoom = 1f;
                _pan = Vector2.zero;

                if (string.Equals(Path.GetExtension(path), ".pdf", StringComparison.OrdinalIgnoreCase))
                {
                    _pdf = PdfiumDocument.Open(path);
                    ShowPdfPage(0);
                }
                else
                {
                    var bytes = File.ReadAllBytes(path);
                    _texture = new Texture2D(2, 2, TextureFormat.RGBA32, false, false);
                    if (!ImageConversion.LoadImage(_texture, bytes, true)) throw new InvalidDataException("Unity could not decode this image.");
                    _image.image = _texture;
                    _hasContent = true;
                    _info.text = Path.GetFileName(path);
                    RefreshControls();
                    Fit();
                }
            }
            catch (Exception exception)
            {
                CloseDocument();
                DestroyTexture();
                _hasContent = false;
                _image.image = null;
                _info.text = "Could not open file.";
                RefreshControls();
                EditorUtility.DisplayDialog("Reference Viewer", exception.Message, "OK");
            }
        }

        private void ShowPdfPage(int page)
        {
            if (_pdf == null || page < 0 || page >= _pdf.PageCount) return;
            DestroyTexture();
            _page = page;
            _texture = _pdf.RenderPage(page);
            _image.image = _texture;
            _hasContent = true;
            _info.text = $"{Path.GetFileName(_path)}  ·  {page + 1} / {_pdf.PageCount}";
            RefreshControls();
            Fit();
        }

        private void Fit()
        {
            if (!_hasContent || _texture == null || _viewport == null) return;
            float viewWidth = _viewport.contentRect.width;
            float viewHeight = _viewport.contentRect.height;
            if (viewWidth <= 0 || viewHeight <= 0) return;
            _fitScale = Mathf.Min(viewWidth / _texture.width, viewHeight / _texture.height) * FitPadding;
            _zoom = 1f;
            _pan = Vector2.zero;
            LayoutImage();
        }

        private void SetZoom(float zoom)
        {
            if (!_hasContent || _texture == null) return;
            var center = _viewport.contentRect.center;
            ZoomAt(Mathf.Clamp(zoom, MinZoom, MaxZoom), center);
        }

        private void OnWheel(WheelEvent evt)
        {
            if (!_hasContent) return;
            float zoom = Mathf.Clamp(_zoom * Mathf.Pow(WheelZoomSensitivity, -evt.delta.y / WheelDeltaScale), MinZoom, MaxZoom);
            ZoomAt(zoom, evt.localMousePosition);
            evt.StopPropagation();
        }

        private void ZoomAt(float zoom, Vector2 pointer)
        {
            if (_texture == null || _viewport == null) return;
            var size = DisplaySize();
            float oldLeft = (_viewport.contentRect.width - size.x) * 0.5f + _pan.x;
            float oldTop = (_viewport.contentRect.height - size.y) * 0.5f + _pan.y;
            float xRatio = (pointer.x - oldLeft) / Mathf.Max(size.x, 1f);
            float yRatio = (pointer.y - oldTop) / Mathf.Max(size.y, 1f);
            _zoom = zoom;
            var newSize = DisplaySize();
            _pan.x = pointer.x - xRatio * newSize.x - (_viewport.contentRect.width - newSize.x) * 0.5f;
            _pan.y = pointer.y - yRatio * newSize.y - (_viewport.contentRect.height - newSize.y) * 0.5f;
            LayoutImage();
        }

        private void OnViewportResize(GeometryChangedEvent evt)
        {
            if (_hasContent && Mathf.Approximately(_zoom, 1f)) Fit();
            else LayoutImage();
        }

        private void LayoutImage()
        {
            if (_image == null || _texture == null) return;
            Vector2 size = DisplaySize();
            _image.style.width = size.x;
            _image.style.height = size.y;
            _image.style.left = (_viewport.contentRect.width - size.x) * 0.5f + _pan.x;
            _image.style.top = (_viewport.contentRect.height - size.y) * 0.5f + _pan.y;
            _image.MarkDirtyRepaint();
        }

        private Vector2 DisplaySize() => new(_texture.width * _fitScale * _zoom, _texture.height * _fitScale * _zoom);

        private void OnPanStart(Vector2 position)
        {
            _pointerDown = position;
            _panOnPointerDown = _pan;
        }

        private void OnPanMove(Vector2 position)
        {
            _pan = _panOnPointerDown + position - _pointerDown;
            LayoutImage();
        }

        private void RefreshControls()
        {
            if (_previousPage == null || _nextPage == null) return;
            bool isPdf = _pdf != null;
            _previousPage.SetEnabled(isPdf && _page > 0);
            _nextPage.SetEnabled(isPdf && _page + 1 < _pdf.PageCount);
        }

        private void CloseDocument()
        {
            _pdf?.Dispose();
            _pdf = null;
        }

        private void DestroyTexture()
        {
            if (_texture != null) DestroyImmediate(_texture);
            _texture = null;
            if (_image != null) _image.image = null;
        }

        private sealed class PanManipulator : PointerManipulator
        {
            private readonly Action<Vector2> _start;
            private readonly Action<Vector2> _move;
            private int _pointerId = -1;

            public PanManipulator(Action<Vector2> start, Action<Vector2> move)
            {
                _start = start;
                _move = move;
            }

            protected override void RegisterCallbacksOnTarget()
            {
                target.RegisterCallback<PointerDownEvent>(OnPointerDown);
                target.RegisterCallback<PointerMoveEvent>(OnPointerMove);
                target.RegisterCallback<PointerUpEvent>(OnPointerUp);
                target.RegisterCallback<PointerCaptureOutEvent>(OnPointerCaptureOut);
            }

            protected override void UnregisterCallbacksFromTarget()
            {
                target.UnregisterCallback<PointerDownEvent>(OnPointerDown);
                target.UnregisterCallback<PointerMoveEvent>(OnPointerMove);
                target.UnregisterCallback<PointerUpEvent>(OnPointerUp);
                target.UnregisterCallback<PointerCaptureOutEvent>(OnPointerCaptureOut);
            }

            private void OnPointerDown(PointerDownEvent evt)
            {
                if (evt.button != 0 || target.panel == null) return;
                _pointerId = evt.pointerId;
                target.CapturePointer(_pointerId);
                _start(evt.localPosition);
                evt.StopPropagation();
            }

            private void OnPointerMove(PointerMoveEvent evt)
            {
                if (_pointerId != evt.pointerId || !target.HasPointerCapture(_pointerId)) return;
                _move(evt.localPosition);
                evt.StopPropagation();
            }

            private void OnPointerUp(PointerUpEvent evt)
            {
                if (_pointerId != evt.pointerId) return;
                target.ReleasePointer(_pointerId);
                _pointerId = -1;
                evt.StopPropagation();
            }

            private void OnPointerCaptureOut(PointerCaptureOutEvent evt)
            {
                _pointerId = -1;
            }
        }
    }
}
