using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace SimplexLP
{
    // Задача в текстовом виде (значения ячеек как строки)
    public class Problem
    {
        public int N;              // число переменных
        public int M;              // число ограничений
        public bool Max = true;    // true - максимум, false - минимум
        public string[] C;         // коэффициенты целевой функции
        public string[,] A;        // коэффициенты ограничений
        public string[] B;         // правые части
    }

    public static class ProblemIO
    {
        public const int MaxSize = 10;

        // Формат файла:
        //   n m max|min
        //   c1 ... cn
        //   a11 ... a1n b1
        //   ...
        // после пустой строки может идти результат решения
        public static string Serialize(Problem p)
        {
            var sb = new StringBuilder();
            sb.AppendLine(p.N + " " + p.M + " " + (p.Max ? "max" : "min"));
            sb.AppendLine(string.Join(" ", p.C));
            for (int i = 0; i < p.M; i++)
            {
                var parts = new List<string>();
                for (int j = 0; j < p.N; j++) parts.Add(p.A[i, j]);
                parts.Add(p.B[i]);
                sb.AppendLine(string.Join(" ", parts));
            }
            return sb.ToString();
        }

        public static Problem Parse(string[] allLines)
        {
            // блок данных - строки до первой пустой строки
            string[] lines = allLines.TakeWhile(l => l.Trim() != "").ToArray();
            if (lines.Length < 3)
                throw new Exception("В файле должно быть минимум 3 строки: размеры, целевая функция и ограничения.");

            string[] head = Split(lines[0]);
            int n, m;
            if (head.Length != 3 || !int.TryParse(head[0], out n) || !int.TryParse(head[1], out m))
                throw new Exception("Первая строка должна иметь вид: n m max (или min).");
            if (n < 1 || n > MaxSize || m < 1 || m > MaxSize)
                throw new Exception("Число переменных и ограничений должно быть от 1 до " + MaxSize + ".");

            string goal = head[2].ToLowerInvariant();
            if (goal != "max" && goal != "min")
                throw new Exception("Цель должна быть max или min.");

            if (lines.Length != m + 2)
                throw new Exception("Ожидалось строк данных: " + (m + 2) + ", найдено: " + lines.Length + ".");

            var p = new Problem { N = n, M = m, Max = goal == "max" };

            p.C = Split(lines[1]);
            if (p.C.Length != n)
                throw new Exception("В строке целевой функции должно быть " + n + " чисел.");

            p.A = new string[m, n];
            p.B = new string[m];
            for (int i = 0; i < m; i++)
            {
                string[] row = Split(lines[i + 2]);
                if (row.Length != n + 1)
                    throw new Exception("В строке ограничения " + (i + 1) + " должно быть " + (n + 1) +
                                        " чисел (" + n + " коэффициентов и правая часть).");
                for (int j = 0; j < n; j++) p.A[i, j] = row[j];
                p.B[i] = row[n];
            }

            Validate(p);   // проверяем, что все значения - числа
            return p;
        }

        // Перевод строковых значений в дроби
        public static void ToNumbers(Problem p, out Fraction[] c, out Fraction[,] a, out Fraction[] b)
        {
            c = new Fraction[p.N];
            a = new Fraction[p.M, p.N];
            b = new Fraction[p.M];
            for (int j = 0; j < p.N; j++)
                c[j] = ParseCell(p.C[j], "коэффициент целевой функции при x" + (j + 1));
            for (int i = 0; i < p.M; i++)
            {
                for (int j = 0; j < p.N; j++)
                    a[i, j] = ParseCell(p.A[i, j], "коэффициент ограничения " + (i + 1) + " при x" + (j + 1));
                b[i] = ParseCell(p.B[i], "правая часть ограничения " + (i + 1));
            }
        }

        // Проверка: все значения заполнены и являются числами
        public static void Validate(Problem p)
        {
            Fraction[] c; Fraction[,] a; Fraction[] b;
            ToNumbers(p, out c, out a, out b);
        }

        private static Fraction ParseCell(string text, string what)
        {
            if (string.IsNullOrWhiteSpace(text))
                throw new Exception("Не заполнено значение: " + what + ".");
            try { return Fraction.Parse(text); }
            catch (FormatException ex) { throw new Exception(what + ": " + ex.Message); }
        }

        private static string[] Split(string s)
        {
            return s.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
        }
    }
}