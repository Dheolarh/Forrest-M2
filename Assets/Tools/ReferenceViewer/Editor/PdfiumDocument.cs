using System;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;

namespace Forest.ReferenceViewer
{
    internal sealed class PdfiumDocument : IDisposable
    {
        private const string Library = "pdfium";
        private const int BitmapBgra = 4;
        private const int RenderAnnotations = 1;
        private const float MaxRenderDimension = 8192f;
        private const float MaxRenderPixels = 16_000_000f;
        private const float RenderScale = 2f;
        private static int _openDocuments;
        private IntPtr _document;
        private bool _acquired;

        public int PageCount { get; private set; }

        public static PdfiumDocument Open(string path)
        {
            var result = new PdfiumDocument();
            try
            {
                result.AcquireLibrary();
                byte[] utf8Path = Encoding.UTF8.GetBytes(path + "\0");
                GCHandle pinnedPath = GCHandle.Alloc(utf8Path, GCHandleType.Pinned);
                try
                {
                    result._document = FPDF_LoadDocument(pinnedPath.AddrOfPinnedObject(), IntPtr.Zero);
                }
                finally
                {
                    pinnedPath.Free();
                }

                if (result._document == IntPtr.Zero)
                    throw new InvalidOperationException("PDFium could not open this PDF. It may be password protected or damaged.");

                result.PageCount = FPDF_GetPageCount(result._document);
                if (result.PageCount < 1)
                    throw new InvalidOperationException("This PDF does not contain any pages.");
                return result;
            }
            catch
            {
                result.Dispose();
                throw;
            }
        }

        public Texture2D RenderPage(int pageIndex)
        {
            IntPtr page = FPDF_LoadPage(_document, pageIndex);
            if (page == IntPtr.Zero) throw new InvalidOperationException("PDFium could not load this page.");

            try
            {
                float widthPoints = FPDF_GetPageWidthF(page);
                float heightPoints = FPDF_GetPageHeightF(page);
                float scale = Mathf.Min(RenderScale, MaxRenderDimension / Mathf.Max(widthPoints, heightPoints));
                scale = Mathf.Min(scale, Mathf.Sqrt(MaxRenderPixels / (widthPoints * heightPoints)));
                int width = Mathf.Max(1, Mathf.CeilToInt(widthPoints * scale));
                int height = Mathf.Max(1, Mathf.CeilToInt(heightPoints * scale));
                var pixels = new byte[width * height * 4];
                GCHandle pinnedPixels = GCHandle.Alloc(pixels, GCHandleType.Pinned);
                IntPtr bitmap = IntPtr.Zero;
                try
                {
                    bitmap = FPDFBitmap_CreateEx(width, height, BitmapBgra, pinnedPixels.AddrOfPinnedObject(), width * 4);
                    if (bitmap == IntPtr.Zero) throw new InvalidOperationException("PDFium could not create a page image.");
                    if (FPDFBitmap_FillRect(bitmap, 0, 0, width, height, 0xFFFFFFFF) == 0)
                        throw new InvalidOperationException("PDFium could not clear the page image.");
                    FPDF_RenderPageBitmap(bitmap, page, 0, 0, width, height, 0, RenderAnnotations);
                }
                finally
                {
                    if (bitmap != IntPtr.Zero) FPDFBitmap_Destroy(bitmap);
                    pinnedPixels.Free();
                }

                FlipRows(pixels, width, height);
                var texture = new Texture2D(width, height, TextureFormat.BGRA32, false, false)
                {
                    name = "PDF Reference Page"
                };
                texture.LoadRawTextureData(pixels);
                texture.Apply(false, true);
                return texture;
            }
            finally
            {
                FPDF_ClosePage(page);
            }
        }

        public void Dispose()
        {
            if (_document != IntPtr.Zero)
            {
                FPDF_CloseDocument(_document);
                _document = IntPtr.Zero;
            }
            if (!_acquired) return;
            _acquired = false;
            if (--_openDocuments == 0) FPDF_DestroyLibrary();
        }

        private void AcquireLibrary()
        {
            if (_openDocuments == 0) FPDF_InitLibrary();
            _openDocuments++;
            _acquired = true;
        }

        private static void FlipRows(byte[] pixels, int width, int height)
        {
            int stride = width * 4;
            var row = new byte[stride];
            for (int y = 0; y < height / 2; y++)
            {
                int opposite = height - y - 1;
                Buffer.BlockCopy(pixels, y * stride, row, 0, stride);
                Buffer.BlockCopy(pixels, opposite * stride, pixels, y * stride, stride);
                Buffer.BlockCopy(row, 0, pixels, opposite * stride, stride);
            }
        }

        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)] private static extern void FPDF_InitLibrary();
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)] private static extern void FPDF_DestroyLibrary();
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)] private static extern IntPtr FPDF_LoadDocument(IntPtr filePath, IntPtr password);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)] private static extern void FPDF_CloseDocument(IntPtr document);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)] private static extern int FPDF_GetPageCount(IntPtr document);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)] private static extern IntPtr FPDF_LoadPage(IntPtr document, int pageIndex);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)] private static extern void FPDF_ClosePage(IntPtr page);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)] private static extern float FPDF_GetPageWidthF(IntPtr page);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)] private static extern float FPDF_GetPageHeightF(IntPtr page);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)] private static extern IntPtr FPDFBitmap_CreateEx(int width, int height, int format, IntPtr firstScan, int stride);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)] private static extern void FPDFBitmap_Destroy(IntPtr bitmap);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)] private static extern int FPDFBitmap_FillRect(IntPtr bitmap, int left, int top, int width, int height, uint color);
        [DllImport(Library, CallingConvention = CallingConvention.Cdecl)] private static extern void FPDF_RenderPageBitmap(IntPtr bitmap, IntPtr page, int startX, int startY, int sizeX, int sizeY, int rotate, int flags);
    }
}
