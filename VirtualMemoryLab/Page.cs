using System;

namespace VirtualMemoryLab
{
    public class Page
    {
        public long PageNumber { get; set; } = -1;

        public bool IsModified { get; set; } = false;

        public DateTime LastAccessTime { get; set; } = DateTime.MinValue;

        public byte[] BitMap { get; }
        public int[] Data { get; }

        public Page()
        {
            BitMap = new byte[VmConstants.BitMapSize];
            Data = new int[VmConstants.ElementsPerPage];
        }
    }
}