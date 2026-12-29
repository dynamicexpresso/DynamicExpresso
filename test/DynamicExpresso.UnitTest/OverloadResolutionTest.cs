using System;
using NUnit.Framework;

namespace DynamicExpresso.UnitTest
{
	[TestFixture]
	public class OverloadResolutionTest
	{
		private static readonly Interpreter _target = new Interpreter(InterpreterOptions.Default | InterpreterOptions.LambdaExpressions)
			.Reference(typeof(Api))
			.Reference(typeof(Selectors));

		public static class Api
		{
			public static string Pick<T>(T a, T b) => "normal";
			public static string Pick<T>(int a, T b, int c = 0) => "optional";

			public static string Pack<T>(T a, T b) => "normal";
			public static string Pack<T>(int a, T b, params int[] rest) => "params";

			public static string PickBy<T>(Func<string, T> f) => "normal";
			public static string PickBy<T>(Func<string, int> f, int c = 0) => "optional";

			public static string Map(Func<string, int> f, params int[] rest) => "int";
			public static string Map(Func<string, bool> f) => "bool";

			public static string Run(Action<string> f) => "action";
			public static string Run(Func<string, int> f) => "int";
		}

		[TestCase("Pick(1, 2)", "normal")]
		[TestCase("Pack(1, 2)", "normal")]
		[TestCase("PickBy(x => x.Length)", "normal")]
		[TestCase("Map(x => x.Length)", "int")]
		[TestCase("Run(x => x.Trim())", "action")]
		[TestCase("Run(x => x.IndexOf(x))", "int")]
		public void Selects_the_same_overload_as_CSharp(string call, string expected)
		{
			Assert.That(_target.Eval("Api." + call), Is.EqualTo(expected));
		}

		public static class Selectors
		{
			public static string A(Func<ulong, double> f) => "double";
			public static string A(Func<ulong, long> f) => "long";
			public static string A(Func<ulong, decimal> f) => "decimal";

			public static string B(Func<ulong, decimal> f) => "decimal";
			public static string B(Func<ulong, double> f) => "double";
			public static string B(Func<ulong, long> f) => "long";

			public static string C(Func<ulong, long> f) => "long";
			public static string C(Func<ulong, decimal> f) => "decimal";
			public static string C(Func<ulong, double> f) => "double";
		}

		[Test]
		public void Declaration_order_does_not_change_the_overload([Values("A", "B", "C")] string method)
		{
			// C# reports an ambiguous call, because ulong converts to double and decimal
			Assert.That(_target.Eval($"Selectors.{method}(x => x)"), Is.EqualTo("decimal"));
		}
	}
}
