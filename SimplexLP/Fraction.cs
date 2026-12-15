using System;
using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;

namespace SimplexLP
{
    // Обыкновенная дробь (точная арифметика, без ошибок округления)
    public struct Fraction : IComparable<Fraction>, IEquatable<Fraction>
    {
        private readonly BigInteger num;
        private readonly BigInteger den;   // 0 означает 1 (значение по умолчанию для struct)

        public BigInteger Num { get { return num; } }
        public BigInteger Den { get { return den.IsZero ? BigInteger.One : den; } }

        public static readonly Fraction Zero = new Fraction(0);
        public static readonly Fraction One = new Fraction(1);

        public Fraction(BigInteger n)
        {
            num = n;
            den = BigInteger.One;
        }

        public Fraction(BigInteger n, BigInteger d)
        {
            if (d.IsZero) throw new DivideByZeroException("Деление на ноль.");
            if (d.Sign < 0) { n = -n; d = -d; }
            BigInteger g = BigInteger.GreatestCommonDivisor(BigInteger.Abs(n), d);
            if (!g.IsZero && !g.IsOne) { n /= g; d /= g; }
            num = n;
            den = d;
        }

        public bool IsZero { get { return num.IsZero; } }
        public bool IsInteger { get { return Den.IsOne; } }

        public static Fraction operator +(Fraction a, Fraction b)
        { return new Fraction(a.Num * b.Den + b.Num * a.Den, a.Den * b.Den); }
        public static Fraction operator -(Fraction a, Fraction b)
        { return new Fraction(a.Num * b.Den - b.Num * a.Den, a.Den * b.Den); }
        public static Fraction operator *(Fraction a, Fraction b)
        { return new Fraction(a.Num * b.Num, a.Den * b.Den); }
        public static Fraction operator /(Fraction a, Fraction b)
        { return new Fraction(a.Num * b.Den, a.Den * b.Num); }
        public static Fraction operator -(Fraction a)
        { return new Fraction(-a.Num, a.Den); }

        public int CompareTo(Fraction other)
        { return (Num * other.Den).CompareTo(other.Num * Den); }
        public bool Equals(Fraction other) { return CompareTo(other) == 0; }
        public override bool Equals(object obj) { return obj is Fraction && Equals((Fraction)obj); }
        public override int GetHashCode() { return Num.GetHashCode() ^ Den.GetHashCode(); }

        public static bool operator ==(Fraction a, Fraction b) { return a.CompareTo(b) == 0; }
        public static bool operator !=(Fraction a, Fraction b) { return a.CompareTo(b) != 0; }
        public static bool operator <(Fraction a, Fraction b) { return a.CompareTo(b) < 0; }
        public static bool operator >(Fraction a, Fraction b) { return a.CompareTo(b) > 0; }
        public static bool operator <=(Fraction a, Fraction b) { return a.CompareTo(b) <= 0; }
        public static bool operator >=(Fraction a, Fraction b) { return a.CompareTo(b) >= 0; }

        public static implicit operator Fraction(int v) { return new Fraction(v); }

        public double ToDouble() { return (double)Num / (double)Den; }

        public override string ToString()
        {
            return IsInteger ? Num.ToString() : Num + "/" + Den;
        }

        // Приближённое десятичное значение (для вывода рядом с дробью)
        public string Approx()
        {
            return ToDouble().ToString("0.####", new CultureInfo("ru-RU"));
        }

        // Разбор числа: 5, -3, 0.5, 0,5 или обыкновенная дробь 7/2
        public static Fraction Parse(string text)
        {
            if (text == null) throw new FormatException("Пустое значение.");
            string s = text.Trim().Replace(',', '.');
            if (s.Length == 0) throw new FormatException("Пустое значение.");

            string[] parts = s.Split('/');
            if (parts.Length > 2) throw new FormatException("Некорректное число: " + text.Trim());

            Fraction value = ParseDecimal(parts[0], text);
            if (parts.Length == 2)
            {
                Fraction d = ParseDecimal(parts[1], text);
                if (d.IsZero) throw new FormatException("Знаменатель равен нулю: " + text.Trim());
                value = value / d;
            }
            return value;
        }

        private static Fraction ParseDecimal(string s, string original)
        {
            s = s.Trim();
            if (!Regex.IsMatch(s, @"^[+-]?\d+(\.\d+)?$"))
                throw new FormatException("Некорректное число: " + original.Trim());

            bool neg = s.StartsWith("-");
            s = s.TrimStart('+', '-');
            int dot = s.IndexOf('.');
            BigInteger n, d = BigInteger.One;
            if (dot < 0)
            {
                n = BigInteger.Parse(s, CultureInfo.InvariantCulture);
            }
            else
            {
                string digits = s.Remove(dot, 1);
                n = BigInteger.Parse(digits, CultureInfo.InvariantCulture);
                d = BigInteger.Pow(10, s.Length - dot - 1);
            }
            return new Fraction(neg ? -n : n, d);
        }
    }
}