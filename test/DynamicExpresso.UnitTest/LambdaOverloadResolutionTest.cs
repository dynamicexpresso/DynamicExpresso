using System;
using DynamicExpresso.Exceptions;
using NUnit.Framework;

namespace DynamicExpresso.UnitTest
{
	[TestFixture]
	public class LambdaOverloadResolutionTest
	{
		private static Interpreter CreateInterpreter()
		{
			return new Interpreter(
				InterpreterOptions.Default |
				InterpreterOptions.LambdaExpressions)
				.Reference(typeof(Api));
		}

		public static class Api
		{
			public static string Nested(Func<string, Func<string, double>> f) => "double";
			public static string Nested(Func<string, Func<string, int>> f) => "int";

			public static string Pick<T>(T value, Func<string, long> f) => "generic";
			public static string Pick(long value, Func<string, int> f) => "non-generic";

			public static string Number(Func<string, long> f) => "long";
			public static string Number(Func<string, short> f) => "short";

			public static string Run(Action<string> f) => "action";
			public static string Run(Func<string, short> f) => "short";

			public static string Reference(Func<string, object> f) => "object";
			public static string Reference(Func<string, string> f) => "string";

			public static string Value(Func<string, int> f) => "int";
			public static string Value(Func<string, string> f) => "string";

			public static string Generic<T>(Func<string, T> f) => "generic";
			public static string Generic(Func<string, string> f) => "string";

			public static string Pack(params Func<string, int>[] selectors) => "params";
			public static string Pack(Func<string, bool> predicate) => "bool";
		}

		[Test]
		public void Nested_lambda_preserves_the_inner_delegate_type()
		{
			Assert.That(
				CreateInterpreter().Eval("Api.Nested(s => x => x.Length)"),
				Is.EqualTo(Api.Nested(s => x => x.Length)));
		}

		[Test, SetUICulture("en-US")]
		public void Conflicting_argument_preferences_remain_ambiguous()
		{
			// Roslyn: CS0121. The first overload is better for 0,
			// the second for the lambda.
			Assert.That(
				() => CreateInterpreter().Parse("Api.Pick(0, s => s.Length)"),
				Throws.TypeOf<ParseException>()
					.With.Message.Contains("Ambiguous invocation"));
		}

		[Test]
		public void Integer_literal_can_convert_implicitly_to_short()
		{
			Assert.That(
				CreateInterpreter().Eval("Api.Number(s => 1)"),
				Is.EqualTo(Api.Number(s => 1)));
		}

		[Test]
		public void Integer_literal_is_not_a_valid_action_body()
		{
			Assert.That(
				CreateInterpreter().Eval("Api.Run(s => 1)"),
				Is.EqualTo(Api.Run(s => 1)));
		}

		[Test]
		public void Null_literal_prefers_string_over_object()
		{
			Assert.That(
				CreateInterpreter().Eval("Api.Reference(s => null)"),
				Is.EqualTo(Api.Reference(s => null)));
		}

		[Test]
		public void Null_literal_cannot_convert_to_int()
		{
			Assert.That(
				CreateInterpreter().Eval("Api.Value(s => null)"),
				Is.EqualTo(Api.Value(s => null)));
		}

		[Test]
		public void Null_literal_does_not_infer_a_generic_return_type()
		{
			Assert.That(
				CreateInterpreter().Eval("Api.Generic(s => null)"),
				Is.EqualTo(Api.Generic(s => null)));
		}

		[Test]
		public void Expanded_params_accepts_a_lambda_when_another_overload_rejects_it()
		{
			Assert.That(
				CreateInterpreter().Eval("Api.Pack(s => s.Length)"),
				Is.EqualTo(Api.Pack(s => s.Length)));
		}
	}
}
