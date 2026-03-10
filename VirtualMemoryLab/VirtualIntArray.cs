using System;
using System.IO;
using System.Text;

namespace VirtualMemoryLab
{
    public class VirtualIntArray : IDisposable
    {
        private string? _filePath;
        private FileStream? _stream;
        private BinaryReader? _reader;
        private BinaryWriter? _writer;

        private readonly Page[] _buffer;

        public long ArraySize { get; private set; }
        public char ArrayType { get; private set; }
        public long PageCount { get; private set; }

        public bool IsOpen => _stream != null && _reader != null && _writer != null;

        public VirtualIntArray()
        {
            _buffer = new Page[VmConstants.BufferPageCount];
            for (int i = 0; i < _buffer.Length; i++)
                _buffer[i] = new Page();
        }

        public void Create(string filePath, long arraySize)
        {
            if (arraySize <= 0)
                throw new ArgumentException("Размер массива должен быть больше 0.");

            Close();

            _filePath = filePath;
            ArraySize = arraySize;
            ArrayType = VmConstants.IntArrayType;
            PageCount = (arraySize + VmConstants.ElementsPerPage - 1) / VmConstants.ElementsPerPage;

            _stream = new FileStream(filePath, FileMode.Create, FileAccess.ReadWrite, FileShare.Read);
            _reader = new BinaryReader(_stream, VmConstants.TextEncoding, leaveOpen: true);
            _writer = new BinaryWriter(_stream, VmConstants.TextEncoding, leaveOpen: true);

            WriteHeader();

            for (long i = 0; i < PageCount; i++)
            {
                _writer.Write(new byte[VmConstants.BitMapSize]);
                _writer.Write(new byte[VmConstants.PageDataSize]);
            }

            _writer.Flush();
            ResetBuffer();
        }

        public void Open(string filePath)
        {
            Close();

            if (!File.Exists(filePath))
                throw new FileNotFoundException("Файл не найден.", filePath);

            _filePath = filePath;
            _stream = new FileStream(filePath, FileMode.Open, FileAccess.ReadWrite, FileShare.Read);
            _reader = new BinaryReader(_stream, VmConstants.TextEncoding, leaveOpen: true);
            _writer = new BinaryWriter(_stream, VmConstants.TextEncoding, leaveOpen: true);

            ReadAndValidateHeader();
            ResetBuffer();
        }

        public void Close()
        {
            FlushAllPages();

            _writer?.Dispose();
            _reader?.Dispose();
            _stream?.Dispose();

            _writer = null;
            _reader = null;
            _stream = null;
            _filePath = null;

            ArraySize = 0;
            ArrayType = '\0';
            PageCount = 0;

            ResetBuffer();
        }

        public int Read(long index)
        {
            EnsureOpen();
            CheckIndex(index);

            int bufferIndex = GetPageBufferIndex(index);
            int offsetInPage = (int)(index % VmConstants.ElementsPerPage);

            Page page = _buffer[bufferIndex];
            page.LastAccessTime = DateTime.Now;

            if (!GetBit(page.BitMap, offsetInPage))
                return 0;

            return page.Data[offsetInPage];
        }

        public void Write(long index, int value)
        {
            EnsureOpen();
            CheckIndex(index);

            int bufferIndex = GetPageBufferIndex(index);
            int offsetInPage = (int)(index % VmConstants.ElementsPerPage);

            Page page = _buffer[bufferIndex];
            page.Data[offsetInPage] = value;
            SetBit(page.BitMap, offsetInPage, true);
            page.IsModified = true;
            page.LastAccessTime = DateTime.Now;
        }

        private void WriteHeader()
        {
            if (_stream == null || _writer == null)
                throw new InvalidOperationException("Файл не открыт.");

            _stream.Seek(0, SeekOrigin.Begin);

            _writer.Write(Encoding.ASCII.GetBytes(VmConstants.Signature));
            _writer.Write(ArraySize);
            _writer.Write(ArrayType);
            _writer.Flush();
        }

        private void ReadAndValidateHeader()
        {
            if (_stream == null || _reader == null)
                throw new InvalidOperationException("Файл не открыт.");

            _stream.Seek(0, SeekOrigin.Begin);

            byte[] sig = _reader.ReadBytes(VmConstants.SignatureSize);
            if (sig.Length != VmConstants.SignatureSize)
                throw new InvalidDataException("Файл повреждён: сигнатура отсутствует.");

            string signature = Encoding.ASCII.GetString(sig);
            if (signature != VmConstants.Signature)
                throw new InvalidDataException("Неверная сигнатура файла.");

            ArraySize = _reader.ReadInt64();
            ArrayType = _reader.ReadChar();

            if (ArrayType != VmConstants.IntArrayType)
                throw new InvalidDataException("Файл не является виртуальным массивом int.");

            PageCount = (ArraySize + VmConstants.ElementsPerPage - 1) / VmConstants.ElementsPerPage;
        }

        private int GetPageBufferIndex(long elementIndex)
        {
            long pageNumber = elementIndex / VmConstants.ElementsPerPage;

            for (int i = 0; i < _buffer.Length; i++)
            {
                if (_buffer[i].PageNumber == pageNumber)
                {
                    _buffer[i].LastAccessTime = DateTime.Now;
                    return i;
                }
            }

            for (int i = 0; i < _buffer.Length; i++)
            {
                if (_buffer[i].PageNumber == -1)
                {
                    LoadPage(pageNumber, i);
                    return i;
                }
            }

            int replaceIndex = 0;
            DateTime minTime = _buffer[0].LastAccessTime;

            for (int i = 1; i < _buffer.Length; i++)
            {
                if (_buffer[i].LastAccessTime < minTime)
                {
                    minTime = _buffer[i].LastAccessTime;
                    replaceIndex = i;
                }
            }

            if (_buffer[replaceIndex].IsModified)
                SavePage(replaceIndex);

            LoadPage(pageNumber, replaceIndex);
            return replaceIndex;
        }

        private void LoadPage(long pageNumber, int bufferIndex)
        {
            if (_stream == null || _reader == null)
                throw new InvalidOperationException("Файл не открыт.");

            long offset = GetPageOffset(pageNumber);
            _stream.Seek(offset, SeekOrigin.Begin);

            Page page = _buffer[bufferIndex];

            page.PageNumber = pageNumber;
            page.IsModified = false;
            page.LastAccessTime = DateTime.Now;

            Array.Clear(page.BitMap, 0, page.BitMap.Length);
            Array.Clear(page.Data, 0, page.Data.Length);

            int readMap = _reader.Read(page.BitMap, 0, VmConstants.BitMapSize);
            if (readMap != VmConstants.BitMapSize)
                throw new InvalidDataException("Не удалось полностью прочитать битовую карту страницы.");

            for (int i = 0; i < VmConstants.ElementsPerPage; i++)
            {
                page.Data[i] = _reader.ReadInt32();
            }
        }

        private void SavePage(int bufferIndex)
        {
            if (_stream == null || _writer == null)
                throw new InvalidOperationException("Файл не открыт.");

            Page page = _buffer[bufferIndex];
            if (page.PageNumber < 0)
                return;

            long offset = GetPageOffset(page.PageNumber);
            _stream.Seek(offset, SeekOrigin.Begin);

            _writer.Write(page.BitMap);

            for (int i = 0; i < VmConstants.ElementsPerPage; i++)
                _writer.Write(page.Data[i]);

            _writer.Flush();
            page.IsModified = false;
        }

        private void FlushAllPages()
        {
            if (_stream == null)
                return;

            for (int i = 0; i < _buffer.Length; i++)
            {
                if (_buffer[i].PageNumber != -1 && _buffer[i].IsModified)
                    SavePage(i);
            }
        }

        private long GetPageOffset(long pageNumber)
        {
            return VmConstants.HeaderSize + pageNumber * VmConstants.PageTotalSize;
        }

        private void CheckIndex(long index)
        {
            if (index < 0 || index >= ArraySize)
                throw new IndexOutOfRangeException("Индекс выходит за границы массива.");
        }

        private void EnsureOpen()
        {
            if (!IsOpen)
                throw new InvalidOperationException("Файл виртуального массива не открыт.");
        }

        private void ResetBuffer()
        {
            for (int i = 0; i < _buffer.Length; i++)
                _buffer[i] = new Page();
        }

        private bool GetBit(byte[] map, int bitIndex)
        {
            int byteIndex = bitIndex / 8;
            int bitInByte = bitIndex % 8;
            return (map[byteIndex] & (1 << bitInByte)) != 0;
        }

        private void SetBit(byte[] map, int bitIndex, bool value)
        {
            int byteIndex = bitIndex / 8;
            int bitInByte = bitIndex % 8;

            if (value)
                map[byteIndex] |= (byte)(1 << bitInByte);
            else
                map[byteIndex] &= (byte)~(1 << bitInByte);
        }

        public void Dispose()
        {
            Close();
        }
    }
}