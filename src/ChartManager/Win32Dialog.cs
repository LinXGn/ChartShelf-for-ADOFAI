using System;
using System.Runtime.InteropServices;
using System.Text;

namespace ChartManager
{
    /// <summary>
    /// 纯 Win32 文件选择框。Unity 的 Mono 运行时不带 System.Windows.Forms，
    /// 所以不能直接用 FolderBrowserDialog / OpenFileDialog。
    /// </summary>
    internal static class Win32Dialog
    {
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct OpenFileName
        {
            public int lStructSize;
            public IntPtr hwndOwner;
            public IntPtr hInstance;
            public string lpstrFilter;
            public string lpstrCustomFilter;
            public int nMaxCustFilter;
            public int nFilterIndex;
            public string lpstrFile;
            public int nMaxFile;
            public string lpstrFileTitle;
            public int nMaxFileTitle;
            public string lpstrInitialDir;
            public string lpstrTitle;
            public int Flags;
            public short nFileOffset;
            public short nFileExtension;
            public string lpstrDefExt;
            public IntPtr lCustData;
            public IntPtr lpfnHook;
            public IntPtr lpTemplateName;
            public IntPtr pvReserved;
            public int dwReserved;
            public int FlagsEx;
        }

        [DllImport("comdlg32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool GetOpenFileName(ref OpenFileName ofn);

        private const int OFN_EXPLORER = 0x00080000;
        private const int OFN_FILEMUSTEXIST = 0x00001000;
        private const int OFN_PATHMUSTEXIST = 0x00000800;
        private const int OFN_NOCHANGEDIR = 0x00000008;

        public static string PickFile(string title, string filter)
        {
            try
            {
                var buffer = new string('\0', 1024);
                var ofn = new OpenFileName
                {
                    lStructSize = Marshal.SizeOf(typeof(OpenFileName)),
                    lpstrFilter = filter,
                    lpstrFile = buffer,
                    nMaxFile = buffer.Length,
                    lpstrTitle = title,
                    Flags = OFN_EXPLORER | OFN_FILEMUSTEXIST | OFN_PATHMUSTEXIST | OFN_NOCHANGEDIR
                };

                if (!GetOpenFileName(ref ofn))
                    return null;

                var result = ofn.lpstrFile;
                return string.IsNullOrEmpty(result) ? null : result.TrimEnd('\0');
            }
            catch (Exception e)
            {
                Main.Log("Win32Dialog failed: " + e.Message);
                return null;
            }
        }
    }
}
