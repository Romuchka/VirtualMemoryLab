using System;
using System.IO;
using VirtualMemoryLab;

class Program
{
    static void Main()
    {
        VirtualIntArray? intArray = null;
        FixedStringVirtualArray? charArray = null;
        VarStringVirtualArray? varcharArray = null;

        string? currentType = null;

        Console.WriteLine("VM Console");

        while (true)
        {
            Console.Write("VM> ");

            string? line = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(line))
                continue;

            string[] parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);

            string command = parts[0].ToLower();

            try
            {
                switch (command)
                {

                    case "create":

                        if (parts.Length < 4)
                        {
                            Console.WriteLine("Использование:");
                            Console.WriteLine("Create <file> int <size>");
                            Console.WriteLine("Create <file> char <size> <strlen>");
                            Console.WriteLine("Create <file> varchar <size>");
                            break;
                        }

                        string file = parts[1];
                        string type = parts[2].ToLower();

                        if (File.Exists(file))
                        {
                            Console.WriteLine("Файл уже существует. Используйте Open.");
                            break;
                        }

                        if (type == "int")
                        {
                            int size = int.Parse(parts[3]);

                            intArray = new VirtualIntArray();
                            intArray.Create(file, size);

                            currentType = "int";
                        }

                        else if (type == "char")
                        {
                            if (parts.Length < 5)
                            {
                                Console.WriteLine("Нужно указать длину строки.");
                                break;
                            }

                            int size = int.Parse(parts[3]);
                            int strlen = int.Parse(parts[4]);

                            charArray = new FixedStringVirtualArray();
                            charArray.Create(file, size, strlen);

                            currentType = "char";
                        }

                        else if (type == "varchar")
                        {
                            int size = int.Parse(parts[3]);

                            varcharArray = new VarStringVirtualArray();
                            varcharArray.Create(file, size);

                            currentType = "varchar";
                        }

                        else
                        {
                            Console.WriteLine("Неизвестный тип массива.");
                            break;
                        }

                        Console.WriteLine("Массив создан");

                        break;


                    case "open":

                        if (parts.Length != 2)
                        {
                            Console.WriteLine("Использование: Open <file>");
                            break;
                        }

                        if (currentType != null)
                        {
                            Console.WriteLine("Файл уже открыт.");
                            break;
                        }

                        string filename = parts[1];

                        if (!File.Exists(filename))
                        {
                            Console.WriteLine("Файл не найден.");
                            break;
                        }

                        try
                        {
                            using (FileStream fs = new FileStream(filename, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                            using (BinaryReader br = new BinaryReader(fs))
                            {
                                string signature = System.Text.Encoding.ASCII.GetString(br.ReadBytes(2));

                                if (signature != "VM")
                                {
                                    Console.WriteLine("Неверный формат файла.");
                                    break;
                                }

                                long size = br.ReadInt64();
                                char arrayType = br.ReadChar();

                                if (arrayType == 'I')
                                {
                                    intArray = new VirtualIntArray();
                                    intArray.Open(filename);

                                    charArray = null;
                                    varcharArray = null;

                                    currentType = "int";
                                }

                                else if (arrayType == 'C')
                                {
                                    charArray = new FixedStringVirtualArray();
                                    charArray.Open(filename);

                                    intArray = null;
                                    varcharArray = null;

                                    currentType = "char";
                                }

                                else if (arrayType == 'V')
                                {
                                    varcharArray = new VarStringVirtualArray();
                                    varcharArray.Open(Path.GetFileNameWithoutExtension(filename));

                                    intArray = null;
                                    charArray = null;

                                    currentType = "varchar";
                                }

                                else
                                {
                                    Console.WriteLine("Неизвестный тип массива.");
                                    break;
                                }
                            }

                            Console.WriteLine("Файл открыт. Тип массива: " + currentType);
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine("Ошибка открытия файла: " + ex.Message);
                        }

                        break;


                    case "input":

                        if (currentType == null)
                        {
                            Console.WriteLine("Массив не открыт.");
                            break;
                        }

                        if (parts.Length < 3)
                        {
                            Console.WriteLine("Использование: Input <index> <value>");
                            break;
                        }

                        long index = long.Parse(parts[1]);

                        if (currentType == "int")
                        {
                            if (!int.TryParse(parts[2], out int value))
                            {
                                Console.WriteLine("Ошибка: для массива int нужно вводить число.");
                                break;
                            }

                            intArray!.Write(index, value);
                        }

                        else if (currentType == "char")
                        {
                            charArray!.Write(index, parts[2]);
                        }

                        else if (currentType == "varchar")
                        {
                            varcharArray!.Write(index, parts[2]);
                        }

                        Console.WriteLine("Записано");

                        break;


                    case "print":

                        if (currentType == null)
                        {
                            Console.WriteLine("Массив не открыт.");
                            break;
                        }

                        if (parts.Length < 2)
                        {
                            Console.WriteLine("Укажите индекс элемента.");
                            Console.WriteLine("Использование: Print <index>");
                            break;
                        }

                        long idx = long.Parse(parts[1]);

                        if (currentType == "int")
                            Console.WriteLine(intArray!.Read(idx));

                        else if (currentType == "char")
                            Console.WriteLine(charArray!.Read(idx));

                        else if (currentType == "varchar")
                            Console.WriteLine(varcharArray!.Read(idx));

                        break;

                    case "close":

                        intArray?.Dispose();
                        intArray = null;

                        charArray = null;
                        varcharArray = null;

                        currentType = null;

                        Console.WriteLine("Файл закрыт.");

                        break;

                    case "help":

                        Console.WriteLine("Доступные команды:");
                        Console.WriteLine("Create <имя_файлаe> int <размер>");
                        Console.WriteLine("Create <имя_файла> char <размер> <длина_элемента>");
                        Console.WriteLine("Create <имя_файла> varchar <размер>");
                        Console.WriteLine("Open <имя_файла>");
                        Console.WriteLine("Close <имя_файла>");
                        Console.WriteLine("Input <индекс> <значение>");
                        Console.WriteLine("Print <индекс>");
                        Console.WriteLine("Exit");

                        break;


                    case "exit":

                        intArray?.Dispose();

                        return;


                    default:

                        Console.WriteLine("Неизвестная команда. Введите Help.");

                        break;
                }
            }

            catch (Exception ex)
            {
                Console.WriteLine("Ошибка: " + ex.Message);
            }
        }
    }
}