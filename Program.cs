using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Timers;

namespace WordGame
{
    internal class Program
    {
        //устанавливаем таймер и проверку на то, закончилось ли на нем время
        private static bool timesup = false;
        private static Timer timer1;

        private static HashSet<string> usedWords = new HashSet<string>();
        private static GameLanguage currentLanguage = GameLanguage.English;
        private static Dictionary<char, int> baseLetterCounts = new Dictionary<char, int>();

        //Локализация сообщений под выбранный пользователем язык
        private static Dictionary<GameLanguage, Dictionary<string, string>> localizedMessages =
        new Dictionary<GameLanguage, Dictionary<string, string>>
        {
            [GameLanguage.English] = new Dictionary<string, string>
            {
                ["ChosedLanguage"] = "You have chosen English",
                ["InitialWord"] = "Initial word",
                ["PlayerTurn"] = "Player's turn",
                ["EnterWordPrompt"] = "Enter a word",
                ["WordAccepted"] = "Word accepted",
                ["TryAgain"] = "Try again",
                ["WordInput"] = "Enter starting word(8 to 30 letters)",
                ["WrongLength"] = "Word length must be 8-30 characters",
                ["OnlyLettersAllowed"] = "Word must contain only letters",
                ["OnlyEnglishLetters"] = "Word must contain only English letters",
                ["WordNotEmpty"] = "Word cannot be empty",
                ["WordAlreadyUsed"] = "Word already used",
                ["LetterNotInBaseWord"] = "Letter not found in base word",
                ["TooManyLetters"] = "Too many letters",
                ["Timeout"] = "Time's up!",
                ["GivenTime"] = "You have 20 seconds to enter word",
                ["Victory"] = "Player wins"
            },

            [GameLanguage.Russian] = new Dictionary<string, string>
            {
                ["ChosedLanguage"] = "Вы выбрали русский язык",
                ["InitialWord"] = "Начальное слово",
                ["PlayerTurn"] = "Ход игрока",
                ["EnterWordPrompt"] = "Введите слово",
                ["WordAccepted"] = "Слово принято",
                ["TryAgain"] = "Попробуйте еще раз",
                ["WordInput"] = "Введите начальное слово(от 8 до 30 букв)",
                ["WrongLength"] = "Длина слова должна быть от 8 до 30 символов",
                ["OnlyLettersAllowed"] = "Слово должно содержать только буквы",
                ["OnlyRussianLetters"] = "Слово должно содержать только русские буквы",
                ["WordNotEmpty"] = "Слово не может быть пустым",
                ["WordAlreadyUsed"] = "Слово уже использовалось",
                ["LetterNotInBaseWord"] = "В начальном слове нет буквы",
                ["TooManyLetters"] = "В вашем слове слишком много букв",
                ["Timeout"] = "Время вышло!",
                ["GivenTime"] = "У вас есть 20 секунд на составление слова",
                ["Victory"] = "Победил игрок"
            }
        };

        //Метод для ввода слова с ограничением по времени
        static async Task<string> WordInputWithTimer()
        {
            timesup = false;

            //Настройка таймера на 20 секунд
            timer1 = new Timer(20000);
            timer1.Elapsed += NoTimeLeft;
            timer1.AutoReset = false;
            timer1.Start();

            //Чтение ввода в отдельной задаче
            Task<string> input = Task.Run(() => Console.ReadLine());

            //Ожидаем ввод или истечение времени
            Task ends = await Task.WhenAny(input, Task.Delay(20000));

            timer1.Stop();
            timer1.Dispose();

            //Возвращаем строку, если пользователь успел ввести, иначе - null
            if (ends == input && !timesup)
                return await input;
            else
                return null;
        }

        //Событие, отвечающее за проверку времени
        static void NoTimeLeft(object sender, ElapsedEventArgs e)
        {
            timesup = true;
        }
        //Main асинхронный из-за использования таймера
        static async Task Main(string[] args)
        {
            //Выбор языка для игры
            bool LanguageChoiced = false;
            while (!LanguageChoiced)
            {
                Console.WriteLine("Choose language/Выберите язык");
                Console.WriteLine("1 - English");
                Console.WriteLine("2 - Русский");
                Console.Write("Your choice (1 or 2)/Ваш выбор (1 или 2): ");
                switch (Console.ReadLine())
                {
                    case "1":
                        LanguageChoiced = true;
                        currentLanguage = GameLanguage.English;
                        break;
                    case "2":
                        LanguageChoiced = true;
                        currentLanguage = GameLanguage.Russian;
                        break;
                    default:
                        Console.WriteLine("Invalid input/Неверный ввод");
                        break;
                }
            }
            //Ввод начального слова, из которого будут составляться остальные слова
            Console.Clear();
            Console.WriteLine($"{GetMessage("ChosedLanguage")}");
            string originalWord = InputWord();
            while (!InputValidation(originalWord))
            {
                originalWord = InputWord();
            }
            baseLetterCounts = CountLetters(originalWord.ToLower());

            Console.Clear();
            int currentPlayer = 1;
            bool gameOver = false;
            //Основная часть, где происходит сама игра
            while (!gameOver)
            {
                Console.WriteLine($"{GetMessage("InitialWord")}: {originalWord}");
                Console.WriteLine($"{GetMessage("PlayerTurn")} {currentPlayer}");
                Console.WriteLine($"{GetMessage("GivenTime")}");
                Console.Write($"{GetMessage("EnterWordPrompt")}: ");

                //Используем асинхронный ввод с таймером
                string input = await WordInputWithTimer();

                //Проверяем, не истекло ли время
                if (input == null)
                {
                    Console.WriteLine($"\n{GetMessage("Timeout")}");
                    gameOver = true;
                    DeclareWinner(currentPlayer == 1 ? 2 : 1);
                    break;
                }

                input = input.ToLower();
                bool validation = ValidateWord(input);
                //Проверяем составленное слово на то, подходит ли оно под все условия
                if (validation == true)
                {
                    Console.WriteLine($"{GetMessage("WordAccepted")}");
                    usedWords.Add(input);

                    currentPlayer = currentPlayer == 1 ? 2 : 1;
                    Console.WriteLine();
                }
                else
                {
                    Console.WriteLine($"{GetMessage("TryAgain")}.\n");
                }
            }
        }

        //Метод для ввода начального слова
        static string InputWord()
        {
            Console.WriteLine($"{GetMessage("WordInput")}");
            string word = Console.ReadLine();
            return (word);
        }

        //Проверка начального слова на все условия
        static bool InputValidation(string word)
        {
            if (word.Length < 8 || word.Length > 30)
            {
                Console.WriteLine($"{GetMessage("WrongLength")}");
                return false;
            }
            if (!word.All(char.IsLetter))
            {
                Console.WriteLine($"{GetMessage("OnlyLettersAllowed")}");
                return false;
            }
            if (!IsWordInCorrectLanguage(word))
            {
                if (currentLanguage == GameLanguage.English)
                {
                    Console.WriteLine($"{GetMessage("OnlyEnglishLetters")}");
                }
                else
                    Console.WriteLine($"{GetMessage("OnlyRussianLetters")}");
                return false;
            }
            return true;
        }

        static bool IsWordInCorrectLanguage(string word)
        {
            foreach (char c in word)
            {
                if (!IsLetterInCorrectLanguage(c))
                    return false;
            }
            return true;
        }

        static bool IsLetterInCorrectLanguage(char letter)
        {
            letter = char.ToLower(letter);

            if (currentLanguage == GameLanguage.English)
            {
                return (letter >= 'a' && letter <= 'z');
            }
            else
            {
                return (letter >= 'а' && letter <= 'я') || letter == 'ё';
            }
        }

        //Получение локализованного сообщения по ключу
        static string GetMessage(string messageKey)
        {
            return localizedMessages[currentLanguage][messageKey];
        }

        static Dictionary<char, int> CountLetters(string word)
        {
            var counts = new Dictionary<char, int>();
            foreach (char letter in word)
            {
                if (counts.ContainsKey(letter))
                    counts[letter]++;
                else
                    counts[letter] = 1;
            }
            return counts;
        }

        //Проверка слова, введенного игроком во время игры
        static bool ValidateWord(string word)
        {
            if (string.IsNullOrEmpty(word))
            {
                Console.WriteLine($"{GetMessage("WordNotEmpty")}");
                return false;
            }

            if (usedWords.Contains(word))
            {
                Console.WriteLine($"{GetMessage("WordAlreadyUsed")}");
                return false;
            }

            foreach (char c in word)
            {
                if (!char.IsLetter(c))
                {

                    Console.WriteLine($"{GetMessage("OnlyLettersAllowed")}");
                    return false;
                }

                if (!IsLetterInCorrectLanguage(c))
                {
                    if (currentLanguage == GameLanguage.English)
                    {
                        Console.WriteLine($"{GetMessage("OnlyEnglishLetters")}");
                    }
                    else
                    {
                        Console.WriteLine($"{GetMessage("OnlyRussianLetters")}");
                    }
                    return false;
                }

                if (!baseLetterCounts.ContainsKey(c))
                {
                    Console.WriteLine($"{GetMessage("LetterNotInBaseWord")} '{c}'");
                    return false;
                }

                //Проверяем, что количество этой буквы не превышает доступное в исходном слове
                int countInWord = 0;
                for (int i = 0; i < word.Length; i++)
                {
                    if (word[i] == c)
                    {
                        countInWord++;
                    }
                }
                int countInBase = baseLetterCounts[c];
                if (countInWord > countInBase)
                {
                    Console.WriteLine($"{GetMessage("TooManyLetters")} '{c}'");
                    return false;
                }
            }

            //Если все проверки пройдены
            return true;
        }
        static void DeclareWinner(int winner)
        {
            Console.WriteLine($"\n{GetMessage("Victory")} {winner}!");
        }
    }
}

// Перечисление поддерживаемых языков
enum GameLanguage
{
    English,
    Russian
}
