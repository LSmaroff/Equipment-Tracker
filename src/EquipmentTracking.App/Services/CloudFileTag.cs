using System.IO;
using System.Runtime.InteropServices;

namespace EquipmentTracking.App.Services;

/// <summary>
/// Recognizes files that only carry a leftover cloud-files reparse tag
/// (for example after OneDrive Known Folder Move was turned off and the files
/// were moved back). Such a file holds its full contents locally and is not a
/// link, so record backup may read it. Every other reparse point, including
/// symbolic links, junctions, and cloud files whose data is not local, is
/// still refused.
/// </summary>
public static class CloudFileTag
{
    private const uint CloudTagBase = 0x9000001A;
    private const uint CloudTagSubtypeMask = 0x0000F000;
    private const uint RecallOnOpen = 0x00040000;
    private const uint RecallOnDataAccess = 0x00400000;

    public static bool IsCloudTag(uint reparseTag) =>
        (reparseTag & ~CloudTagSubtypeMask) == CloudTagBase;

    public static bool IsFullyLocalCloudFile(uint attributes, uint reparseTag)
    {
        var fileAttributes = (FileAttributes)attributes;
        if ((fileAttributes & FileAttributes.ReparsePoint) == 0 ||
            (fileAttributes & FileAttributes.Directory) != 0 ||
            (fileAttributes & FileAttributes.Offline) != 0 ||
            (attributes & (RecallOnOpen | RecallOnDataAccess)) != 0)
        {
            return false;
        }

        return IsCloudTag(reparseTag);
    }

    public static bool IsFullyLocalCloudFile(string path)
    {
        if (!OperatingSystem.IsWindows())
        {
            return false;
        }

        var handle = FindFirstFileW(path, out var data);
        if (handle == InvalidHandle)
        {
            return false;
        }

        FindClose(handle);
        return IsFullyLocalCloudFile(data.dwFileAttributes, data.dwReserved0);
    }

    private static readonly nint InvalidHandle = -1;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct Win32FindData
    {
        public uint dwFileAttributes;
        public System.Runtime.InteropServices.ComTypes.FILETIME ftCreationTime;
        public System.Runtime.InteropServices.ComTypes.FILETIME ftLastAccessTime;
        public System.Runtime.InteropServices.ComTypes.FILETIME ftLastWriteTime;
        public uint nFileSizeHigh;
        public uint nFileSizeLow;
        public uint dwReserved0;
        public uint dwReserved1;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string cFileName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 14)]
        public string cAlternateFileName;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern nint FindFirstFileW(string lpFileName, out Win32FindData lpFindFileData);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool FindClose(nint hFindFile);
}
