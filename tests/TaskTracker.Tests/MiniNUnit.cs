using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;

namespace NUnit.Framework
{
    [AttributeUsage(AttributeTargets.Class)]
    public sealed class TestFixtureAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Method)]
    public sealed class TestAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Method)]
    public sealed class SetUpAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Method)]
    public sealed class TearDownAttribute : Attribute { }

    public class AssertionException : Exception
    {
        public AssertionException(string message) : base(message) { }
    }

    public static class Assert
    {
        public static void AreEqual<T>(T expected, T actual, string message = null)
        {
            if (!EqualityComparer<T>.Default.Equals(expected, actual))
                throw new AssertionException(message ?? $"Ожидалось: <{expected}>, получено: <{actual}>.");
        }

        public static void IsTrue(bool condition, string message = null)
        {
            if (!condition) throw new AssertionException(message ?? "Ожидалось true, получено false.");
        }

        public static void IsFalse(bool condition, string message = null)
        {
            if (condition) throw new AssertionException(message ?? "Ожидалось false, получено true.");
        }

        public static void IsNotNull(object obj, string message = null)
        {
            if (obj == null) throw new AssertionException(message ?? "Ожидался непустой объект, получено null.");
        }

        public static void IsNull(object obj, string message = null)
        {
            if (obj != null) throw new AssertionException(message ?? $"Ожидалось null, получено <{obj}>.");
        }

        public static void Greater(double actual, double expected, string message = null)
        {
            if (!(actual > expected)) throw new AssertionException(message ?? $"Ожидалось > {expected}, получено {actual}.");
        }

        public static TException Throws<TException>(Action code, string message = null) where TException : Exception
        {
            try
            {
                code();
            }
            catch (TException ex)
            {
                return ex;
            }
            catch (Exception other)
            {
                throw new AssertionException(message ?? $"Ожидалось исключение {typeof(TException).Name}, но получено {other.GetType().Name}: {other.Message}");
            }
            throw new AssertionException(message ?? $"Ожидалось исключение {typeof(TException).Name}, но метод завершился без ошибки.");
        }
    }
}
