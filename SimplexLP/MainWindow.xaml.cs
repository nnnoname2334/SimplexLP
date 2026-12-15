using Microsoft.Win32;
using System;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.IO;

namespace SimplexLP
{
    public partial class MainWindow : Window
    {
        private int curN, curM;            // размеры текущей таблицы
        private TextBox[] cBoxes;          // коэффициенты целевой функции
        private TextBox[,] aBoxes;         // коэффициенты ограничений
        private TextBox[] bBoxes;          // правые части ограничений

        public MainWindow()
        {
            InitializeComponent();
            BuildTable(3, 5);
        }

        // Создание таблицы ввода n переменных и m ограничений
        private void BuildTable(int n, int m)
        {
            curN = n;
            curM = m;
            gridInput.Children.Clear();
            gridInput.RowDefinitions.Clear();
            gridInput.ColumnDefinitions.Clear();

            // столбцы: подпись, n переменных, знак, правая часть
            for (int j = 0; j < n + 3; j++)
            {
                gridInput.ColumnDefinitions.Add(new ColumnDefinition
                {
                    Width = new GridLength(j == 0 ? 120 : 70)
                });
            }
            for (int i = 0; i < m + 2; i++)
                gridInput.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // заголовки
            for (int j = 0; j < n; j++) AddText("x" + (j + 1), 0, j + 1, true);
            AddText("b (ресурсы)", 0, n + 2, true);

            // целевая функция
            AddText("F =", 1, 0, false);
            cBoxes = new TextBox[n];
            for (int j = 0; j < n; j++) cBoxes[j] = AddBox(1, j + 1);

            // ограничения
            aBoxes = new TextBox[m, n];
            bBoxes = new TextBox[m];
            for (int i = 0; i < m; i++)
            {
                AddText("Ограничение " + (i + 1), i + 2, 0, false);
                for (int j = 0; j < n; j++) aBoxes[i, j] = AddBox(i + 2, j + 1);
                AddText("≤", i + 2, n + 1, true);
                bBoxes[i] = AddBox(i + 2, n + 2);
            }
        }

        private void AddText(string text, int row, int col, bool center)
        {
            var tb = new TextBlock
            {
                Text = text,
                Margin = new Thickness(4),
                VerticalAlignment = VerticalAlignment.Center,
                HorizontalAlignment = center ? HorizontalAlignment.Center : HorizontalAlignment.Left
            };
            Grid.SetRow(tb, row);
            Grid.SetColumn(tb, col);
            gridInput.Children.Add(tb);
        }

        private TextBox AddBox(int row, int col)
        {
            var tb = new TextBox
            {
                Margin = new Thickness(2),
                Height = 26,
                VerticalContentAlignment = VerticalAlignment.Center,
                HorizontalContentAlignment = HorizontalAlignment.Center
            };
            Grid.SetRow(tb, row);
            Grid.SetColumn(tb, col);
            gridInput.Children.Add(tb);
            return tb;
        }

        // Чтение значений из таблицы (как текст)
        private Problem ReadProblem()
        {
            var p = new Problem { N = curN, M = curM, Max = cbGoal.SelectedIndex == 0 };
            p.C = new string[curN];
            p.A = new string[curM, curN];
            p.B = new string[curM];
            for (int j = 0; j < curN; j++) p.C[j] = cBoxes[j].Text.Trim();
            for (int i = 0; i < curM; i++)
            {
                for (int j = 0; j < curN; j++) p.A[i, j] = aBoxes[i, j].Text.Trim();
                p.B[i] = bBoxes[i].Text.Trim();
            }
            return p;
        }

        // Заполнение таблицы данными задачи
        private void FillTable(Problem p)
        {
            BuildTable(p.N, p.M);
            tbN.Text = p.N.ToString();
            tbM.Text = p.M.ToString();
            cbGoal.SelectedIndex = p.Max ? 0 : 1;
            for (int j = 0; j < p.N; j++) cBoxes[j].Text = p.C[j];
            for (int i = 0; i < p.M; i++)
            {
                for (int j = 0; j < p.N; j++) aBoxes[i, j].Text = p.A[i, j];
                bBoxes[i].Text = p.B[i];
            }
        }

        // Кнопка "Создать таблицу"
        private void Create_Click(object sender, RoutedEventArgs e)
        {
            int n, m;
            if (!int.TryParse(tbN.Text, out n) || !int.TryParse(tbM.Text, out m) ||
                n < 1 || n > ProblemIO.MaxSize || m < 1 || m > ProblemIO.MaxSize)
            {
                MessageBox.Show("Число переменных и ограничений должно быть целым числом от 1 до " +
                                ProblemIO.MaxSize + ".", "Ошибка",
                                MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            BuildTable(n, m);
            tbResult.Text = "";
        }

        // Кнопка "Решить"
        private void Solve_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                tbResult.Text = "";
                Problem p = ReadProblem();

                Fraction[] c;
                Fraction[,] a;
                Fraction[] b;
                ProblemIO.ToNumbers(p, out c, out a, out b);

                SimplexResult res = SimplexSolver.Solve(c, a, b, p.Max);
                tbResult.Text = res.Log;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Кнопка "Загрузить из файла"
        private void Load_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Filter = "Текстовые файлы (*.txt)|*.txt|Все файлы (*.*)|*.*"
            };
            if (dlg.ShowDialog() != true) return;

            try
            {
                string[] lines = File.ReadAllLines(dlg.FileName, Encoding.UTF8);
                Problem p = ProblemIO.Parse(lines);   // данные проверяются до заполнения таблицы
                FillTable(p);
                tbResult.Text = "";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось загрузить файл.\n" + ex.Message,
                                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Кнопка "Сохранить в файл"
        private void Save_Click(object sender, RoutedEventArgs e)
        {
            Problem p;
            try
            {
                p = ReadProblem();
                ProblemIO.Validate(p);
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var dlg = new SaveFileDialog
            {
                Filter = "Текстовые файлы (*.txt)|*.txt",
                FileName = "simplex.txt"
            };
            if (dlg.ShowDialog() != true) return;

            try
            {
                // сначала данные задачи (их можно снова загрузить), затем пустая строка и результат
                string text = ProblemIO.Serialize(p);
                if (!string.IsNullOrWhiteSpace(tbResult.Text))
                    text += Environment.NewLine + tbResult.Text;

                File.WriteAllText(dlg.FileName, text, Encoding.UTF8);
                MessageBox.Show("Данные сохранены в файл:\n" + dlg.FileName, "Готово",
                                MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Не удалось сохранить файл.\n" + ex.Message,
                                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Кнопка "Очистить"
        private void Clear_Click(object sender, RoutedEventArgs e)
        {
            foreach (TextBox tb in cBoxes) tb.Clear();
            foreach (TextBox tb in aBoxes) tb.Clear();
            foreach (TextBox tb in bBoxes) tb.Clear();
            tbResult.Clear();
            if (cBoxes.Length > 0) cBoxes[0].Focus();
        }
    }
}