using System;
using System.IO;
using System.Text;

namespace VirtualMemoryLab
{
    public class VarStringVirtualArray
    {
        private FileStream? _indexStream;
        private FileStream? _dataStream;

        private BinaryReader? _indexReader;
        private BinaryWriter? _indexWriter;

        private BinaryReader? _dataReader;
        private BinaryWriter? _dataWriter;

        private long _size;

        public void Create(string name, long size)
        {
            _size = size;

            _indexStream = new FileStream(name + ".vm", FileMode.Create);
            _dataStream = new FileStream(name + ".data", FileMode.Create);

            _indexReader = new BinaryReader(_indexStream);
            _indexWriter = new BinaryWriter(_indexStream);

            _dataReader = new BinaryReader(_dataStream);
            _dataWriter = new BinaryWriter(_dataStream);

            _indexWriter.Write(Encoding.ASCII.GetBytes("VM"));
            _indexWriter.Write(size);
            _indexWriter.Write('V');

            for (long i = 0; i < size; i++)
                _indexWriter.Write(-1L);
        }

        public void Open(string name)
        {
            _indexStream = new FileStream(name + ".vm", FileMode.Open);
            _dataStream = new FileStream(name + ".data", FileMode.Open);

            _indexReader = new BinaryReader(_indexStream);
            _indexWriter = new BinaryWriter(_indexStream);

            _dataReader = new BinaryReader(_dataStream);
            _dataWriter = new BinaryWriter(_dataStream);

            string sig = Encoding.ASCII.GetString(_indexReader.ReadBytes(2));
            if (sig != "VM")
                throw new Exception("Неверный файл");

            _size = _indexReader.ReadInt64();
        }

        public void Write(long index, string value)
        {
            long pos = _dataStream!.Length;

            _dataStream.Seek(pos, SeekOrigin.Begin);

            byte[] bytes = Encoding.UTF8.GetBytes(value);

            _dataWriter!.Write(bytes.Length);
            _dataWriter.Write(bytes);

            long offset = 2 + 8 + 2 + index * 8;

            _indexStream!.Seek(offset, SeekOrigin.Begin);
            _indexWriter!.Write(pos);
        }

        public string Read(long index)
        {
            long offset = 2 + 8 + 2 + index * 8;

            _indexStream!.Seek(offset, SeekOrigin.Begin);

            long pos = _indexReader!.ReadInt64();

            if (pos == -1)
                return "";

            _dataStream!.Seek(pos, SeekOrigin.Begin);

            int len = _dataReader!.ReadInt32();
            byte[] data = _dataReader.ReadBytes(len);

            return Encoding.UTF8.GetString(data);
        }
    }
}