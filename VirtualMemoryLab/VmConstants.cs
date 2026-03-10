using System.Text;

namespace VirtualMemoryLab
{
    public static class VmConstants
    {
        public const string Signature = "VM";
        public const int SignatureSize = 2;

        public const char IntArrayType = 'I';

        public const int IntSize = 4;

        public const int PageDataSize = 512;

        public const int ElementsPerPage = PageDataSize / IntSize;

        public const int BitMapSize = ElementsPerPage / 8;

        public const int PageTotalSize = BitMapSize + PageDataSize;

        public const int BufferPageCount = 3;

        public const int HeaderSize = SignatureSize + 8 + 2;

        public static readonly Encoding TextEncoding = Encoding.UTF8;
    }
}