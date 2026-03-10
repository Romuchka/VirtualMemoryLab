using System;
using System.IO;
using System.Text;

namespace VirtualMemoryLab
{
    public class FixedStringVirtualArray
    {
        private string? _filePath;
        private FileStream? _stream;
        private BinaryReader? _reader;
        private BinaryWriter? _writer;

        private int _stringLength;
        private long _arraySize;

        public void Create(string filePath, long size, int stringLength)
        {
            _filePath = filePath;
            _stringLength = stringLength;
            _arraySize = size;

            _stream = new FileStream(filePath, FileMode.Create, FileAccess.ReadWrite);
            _reader = new BinaryReader(_stream, Encoding.UTF8);
            _writer = new BinaryWriter(_stream, Encoding.UTF8);

            _writer.Write(Encoding.ASCII.GetBytes("VM"));
            _writer.Write(size);
            _writer.Write('C');
            _writer.Write(stringLength);

            byte[] empty = new byte[stringLength];

            for (long i = 0; i < size; i++)
                _writer.Write(empty);

            _writer.Flush();
        }

        public void Open(string filePath)
        {
            _filePath = filePath;

            _stream = new FileStream(filePath, FileMode.Open, FileAccess.ReadWrite);
            _reader = new BinaryReader(_stream, Encoding.UTF8);
            _writer = new BinaryWriter(_stream, Encoding.UTF8);

            string sig = Encoding.ASCII.GetString(_reader.ReadBytes(2));
            if (sig != "VM")
                throw new Exception("Неверный файл");

            _arraySize = _reader.ReadInt64();

            char type = _reader.ReadChar();
            if (type != 'C')
                throw new Exception("Это не char массив");

            _stringLength = _reader.ReadInt32();
        }

        public void Write(long index, string value)
        {
            if (value.Length > _stringLength)
                value = value.Substring(0, _stringLength);

            byte[] data = Encoding.UTF8.GetBytes(value.PadRight(_stringLength));

            long offset = 2 + 8 + 2 + 4 + index * _stringLength;
            _stream!.Seek(offset, SeekOrigin.Begin);

            _writer!.Write(data);
            _writer.Flush();
        }

        public string Read(long index)
        {
            long offset = 2 + 8 + 2 + 4 + index * _stringLength;

            _stream!.Seek(offset, SeekOrigin.Begin);

            byte[] data = _reader!.ReadBytes(_stringLength);

            return Encoding.UTF8.GetString(data).Trim();
        }
    }
}