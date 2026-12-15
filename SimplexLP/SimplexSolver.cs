using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace SimplexLP
{
    public class SimplexResult
    {
        public bool Optimal;        // оптимальный план найден
        public bool Unbounded;      // целевая функция не ограничена
        public Fraction F;          // значение целевой функции
        public Fraction[] X;        // x1..xn
        public Fraction[] Slack;    // дополнительные переменные x(n+1)..x(n+m)
        public string Log;          // подробный ход решения
    }

    public static class SimplexSolver
    {
        // Задача: F = c1*x1 + ... + cn*xn -> max (или min), A*x <= b, x >= 0, b >= 0
        public static SimplexResult Solve(Fraction[] c, Fraction[,] a, Fraction[] b, bool maximize)
        {
            int n = c.Length, m = b.Length;
            for (int i = 0; i < m; i++)
                if (b[i] < Fraction.Zero)
                    throw new Exception("Правая часть ограничения " + (i + 1) +
                                        " отрицательна. Метод применим при b >= 0.");

            var sb = new StringBuilder();
            AppendModel(sb, c, a, b, maximize);

            // Для минимизации решаем задачу на максимум для -F
            Fraction sign = maximize ? Fraction.One : -Fraction.One;

            // Симплекс-таблица: строки - базисные переменные, столбцы - свободные
            Fraction[,] t = new Fraction[m, n + 1];
            for (int i = 0; i < m; i++)
            {
                for (int j = 0; j < n; j++) t[i, j] = a[i, j];
                t[i, n] = b[i];
            }
            Fraction[] f = new Fraction[n + 1];
            for (int j = 0; j < n; j++) f[j] = -(sign * c[j]);
            f[n] = Fraction.Zero;

            string[] free = new string[n];
            string[] basis = new string[m];
            for (int j = 0; j < n; j++) free[j] = "x" + (j + 1);
            for (int i = 0; i < m; i++) basis[i] = "x" + (n + i + 1);

            sb.AppendLine("Приводим задачу к каноническому виду, вводя дополнительные переменные x" +
                          (n + 1) + "..x" + (n + m) + " (остатки ресурсов).");
            sb.AppendLine("Начальный план X0 = (" + string.Join("; ",
                Enumerable.Repeat("0", n).Concat(b.Select(v => v.ToString()))) + ").");
            sb.AppendLine();

            var result = new SimplexResult();
            int iter = 1;
            while (true)
            {
                // разрешающий столбец - наименьший (самый отрицательный) элемент F-строки
                int s = 0;
                for (int j = 1; j < n; j++) if (f[j] < f[s]) s = j;
                bool optimal = f[s] >= Fraction.Zero;

                // разрешающая строка - минимальное симплексное отношение
                int r = -1;
                string[] ratio = new string[m];
                if (!optimal)
                {
                    Fraction best = Fraction.Zero;
                    for (int i = 0; i < m; i++)
                    {
                        if (t[i, s] > Fraction.Zero)
                        {
                            Fraction q = t[i, n] / t[i, s];
                            ratio[i] = q.ToString();
                            if (r < 0 || q < best) { r = i; best = q; }
                        }
                    }
                    if (r >= 0) ratio[r] += " min";
                }

                string[] ord = { "Первая", "Вторая", "Третья", "Четвёртая", "Пятая",
                                 "Шестая", "Седьмая", "Восьмая", "Девятая", "Десятая" };
                string title = iter <= ord.Length ? ord[iter - 1] : iter + "-я";
                sb.AppendLine("Таблица " + iter + ". " + title + " симплекс-таблица");
                AppendTable(sb, basis, free, t, f, ratio, optimal ? -1 : r, optimal ? -1 : s);
                sb.AppendLine();

                if (optimal)
                {
                    sb.AppendLine("План, соответствующий таблице " + iter +
                                  ", оптимален, так как в F-строке нет отрицательных элементов.");
                    result.Optimal = true;
                    break;
                }

                sb.AppendLine("План, соответствующий таблице " + iter +
                              ", не оптимален, так как в F-строке есть отрицательные элементы.");
                if (r < 0)
                {
                    sb.AppendLine("В столбце -" + free[s] + " нет положительных элементов: " +
                                  "целевая функция не ограничена, оптимального плана не существует.");
                    result.Unbounded = true;
                    result.Log = sb.ToString();
                    return result;
                }

                sb.AppendLine("Разрешающий столбец: -" + free[s] + ", разрешающая строка: " + basis[r] +
                              ", разрешающий элемент: " + t[r, s] + ".");
                sb.AppendLine("Улучшение плана: переменные " + basis[r] + " и " + free[s] + " меняются местами.");
                sb.AppendLine();

                Pivot(t, f, r, s, n, m);
                string tmp = basis[r]; basis[r] = free[s]; free[s] = tmp;

                iter++;
                if (iter > 1000) throw new Exception("Превышено допустимое число итераций.");
            }

            // значения переменных
            result.X = new Fraction[n];
            result.Slack = new Fraction[m];
            for (int i = 0; i < m; i++)
            {
                int k = int.Parse(basis[i].Substring(1));   // номер базисной переменной
                if (k <= n) result.X[k - 1] = t[i, n];
                else result.Slack[k - n - 1] = t[i, n];
            }
            result.F = sign * f[n];
            sb.AppendLine();
            AppendAnswer(sb, result, n, m, maximize);
            result.Log = sb.ToString();
            return result;
        }

        // Пересчёт таблицы (модифицированные жордановы исключения)
        private static void Pivot(Fraction[,] t, Fraction[] f, int r, int s, int n, int m)
        {
            Fraction p = t[r, s];
            Fraction[,] nt = new Fraction[m, n + 1];
            Fraction[] nf = new Fraction[n + 1];

            for (int j = 0; j <= n; j++)
                nt[r, j] = (j == s) ? Fraction.One / p : t[r, j] / p;

            for (int i = 0; i < m; i++)
            {
                if (i == r) continue;
                for (int j = 0; j <= n; j++)
                    nt[i, j] = (j == s) ? -t[i, s] / p : t[i, j] - t[i, s] * t[r, j] / p;
            }
            for (int j = 0; j <= n; j++)
                nf[j] = (j == s) ? -f[s] / p : f[j] - f[s] * t[r, j] / p;

            for (int i = 0; i < m; i++)
                for (int j = 0; j <= n; j++) t[i, j] = nt[i, j];
            for (int j = 0; j <= n; j++) f[j] = nf[j];
        }

        private static void AppendTable(StringBuilder sb, string[] basis, string[] free,
                                        Fraction[,] t, Fraction[] f, string[] ratio, int pr, int pc)
        {
            int n = free.Length, m = basis.Length;
            var rows = new List<string[]>();

            var head = new List<string> { "" };
            for (int j = 0; j < n; j++) head.Add("-" + free[j]);
            head.Add("Св.члены");
            head.Add("Отношения");
            rows.Add(head.ToArray());

            for (int i = 0; i < m; i++)
            {
                var row = new List<string> { basis[i] };
                for (int j = 0; j < n; j++)
                {
                    string cell = t[i, j].ToString();
                    row.Add(i == pr && j == pc ? "[" + cell + "]" : cell);
                }
                row.Add(t[i, n].ToString());
                row.Add(ratio[i] ?? "");
                rows.Add(row.ToArray());
            }

            var frow = new List<string> { "F" };
            for (int j = 0; j < n; j++) frow.Add(f[j].ToString());
            frow.Add(f[n].ToString());
            frow.Add("");
            rows.Add(frow.ToArray());

            int cols = n + 3;
            int[] w = new int[cols];
            foreach (var row in rows)
                for (int k = 0; k < cols; k++) w[k] = Math.Max(w[k], row[k].Length);

            foreach (var row in rows)
            {
                var line = new StringBuilder();
                for (int k = 0; k < cols; k++)
                {
                    if (k == 0) line.Append(row[k].PadRight(w[k] + 1));
                    else line.Append(row[k].PadLeft(w[k] + 2));
                }
                sb.AppendLine(line.ToString().TrimEnd());
            }
        }

        private static void AppendModel(StringBuilder sb, Fraction[] c, Fraction[,] a, Fraction[] b, bool maximize)
        {
            int n = c.Length, m = b.Length;
            sb.AppendLine("МАТЕМАТИЧЕСКАЯ МОДЕЛЬ");
            sb.AppendLine("F = " + Poly(c) + " -> " + (maximize ? "max" : "min"));
            sb.AppendLine("Ограничения:");
            for (int i = 0; i < m; i++)
            {
                Fraction[] row = new Fraction[n];
                for (int j = 0; j < n; j++) row[j] = a[i, j];
                sb.AppendLine("  " + Poly(row) + " <= " + b[i]);
            }
            sb.AppendLine(n == 1 ? "  x1 >= 0" : "  x1..x" + n + " >= 0");
            sb.AppendLine();
        }

        private static string Poly(Fraction[] coef)
        {
            var sb = new StringBuilder();
            for (int j = 0; j < coef.Length; j++)
            {
                Fraction v = coef[j];
                if (v.IsZero) continue;
                bool neg = v < Fraction.Zero;
                Fraction abs = neg ? -v : v;
                if (sb.Length > 0) sb.Append(neg ? " - " : " + ");
                else if (neg) sb.Append("-");
                if (abs != Fraction.One) sb.Append(abs.IsInteger ? abs.ToString() : "(" + abs + ")");
                sb.Append("x" + (j + 1));
            }
            return sb.Length == 0 ? "0" : sb.ToString();
        }

        private static string Show(Fraction v)
        {
            return v.IsInteger ? v.ToString() : v + " (≈ " + v.Approx() + ")";
        }

        private static void AppendAnswer(StringBuilder sb, SimplexResult res, int n, int m, bool maximize)
        {
            sb.AppendLine("ОТВЕТ");
            sb.AppendLine("Оптимальный план:");
            for (int j = 0; j < n; j++) sb.AppendLine("  x" + (j + 1) + " = " + Show(res.X[j]));
            sb.AppendLine("Остатки ресурсов (дополнительные переменные):");
            for (int i = 0; i < m; i++)
                sb.AppendLine("  x" + (n + i + 1) + " = " + Show(res.Slack[i]) +
                              (res.Slack[i].IsZero ? "  (ресурс израсходован полностью)" : ""));
            sb.AppendLine((maximize ? "Максимальное" : "Минимальное") + " значение F = " + Show(res.F));
        }
    }
}