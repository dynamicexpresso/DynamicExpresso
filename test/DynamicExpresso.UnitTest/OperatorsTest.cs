using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq.Expressions;
using System.Reflection;
using DynamicExpresso.Exceptions;
using NUnit.Framework;

namespace DynamicExpresso.UnitTest
{
	[TestFixture]
	public class OperatorsTest
	{
		[Test]
		public void Multiplicative_Operators()
		{
			var target = new Interpreter();

			Assert.That(target.Eval("2 * 4"), Is.EqualTo(2 * 4));
			Assert.That(target.Eval("8 / 2"), Is.EqualTo(8 / 2));
			Assert.That(target.Eval("7 % 3"), Is.EqualTo(7 % 3));
		}

		[Test]
		public void Additive_Operators()
		{
			var target = new Interpreter();

			Assert.That(target.Eval("45 + 5"), Is.EqualTo(45 + 5));
			Assert.That(target.Eval("45 - 5"), Is.EqualTo(45 - 5));
			Assert.That(target.Eval("1.0 - 0.5"), Is.EqualTo(1.0 - 0.5));
		}

		[Test]
		public void Unary_Operators()
		{
			var target = new Interpreter();

			Assert.That(target.Eval("-45"), Is.EqualTo(-45));
			Assert.That(target.Eval("+5"), Is.EqualTo(5));
			Assert.That(target.Eval("!true"), Is.EqualTo(false));

			Assert.That(target.Eval("~2"), Is.EqualTo(~2));
			Assert.That(target.Eval("~2ul"), Is.EqualTo(~2ul));
		}

		[Test]
		public void Unary_Operators_Promote_Like_CSharp()
		{
			var target = new Interpreter();
			target.SetVariable("b", (byte)3);
			target.SetVariable("s", (short)-4);
			target.SetVariable("c", 'a');
			target.SetVariable("u", 5u);
			target.SetVariable("nu", (uint?)5u);

			// unary + promotes byte, sbyte, short, ushort and char to int
			Assert.That(target.Eval("+b"), Is.EqualTo(+(byte)3));
			Assert.That(target.Parse("+b").ReturnType, Is.EqualTo(typeof(int)));
			Assert.That(target.Eval("+s"), Is.EqualTo(+(short)-4));
			Assert.That(target.Parse("+s").ReturnType, Is.EqualTo(typeof(int)));
			Assert.That(target.Eval("+c"), Is.EqualTo(+'a'));
			Assert.That(target.Parse("+c").ReturnType, Is.EqualTo(typeof(int)));
			Assert.That(target.Parse("+(ushort)5").ReturnType, Is.EqualTo(typeof(int)));
			Assert.That(target.Parse("+(sbyte)5").ReturnType, Is.EqualTo(typeof(int)));
			Assert.That(target.Parse("+u").ReturnType, Is.EqualTo(typeof(uint)));
			Assert.That(target.Parse("+(byte?)3").ReturnType, Is.EqualTo(typeof(int?)));

			// unary - on uint promotes to long
			Assert.That(target.Eval("-u"), Is.EqualTo(-5L));
			Assert.That(target.Parse("-u").ReturnType, Is.EqualTo(typeof(long)));
			Assert.That(target.Eval("-(uint)4294967295"), Is.EqualTo(-4294967295L));
			Assert.That(target.Eval("-nu"), Is.EqualTo((long?)-5));
			Assert.That(target.Parse("-nu").ReturnType, Is.EqualTo(typeof(long?)));

			// as in C#, there is no unary - for ulong
			Assert.Throws<ParseException>(() => target.Eval("-(ulong)5"));
		}

		[Test]
		public void Shift_Operators()
		{
			var target = new Interpreter();
			var x = 0b_1100_1001_0000_0000_0000_0000_0001_0001;
			target.SetVariable("x", x);

			Assert.That(target.Eval("x >> 4"), Is.EqualTo(x >> 4));
			Assert.That(target.Eval("x << 4"), Is.EqualTo(x << 4));

			// ensure they can be chained
			Assert.That(target.Eval("x >> 1 >> 1 >> 1"), Is.EqualTo(x >> 1 >> 1 >> 1));
			Assert.That(target.Eval("x << 1 << 1 << 1"), Is.EqualTo(x << 1 << 1 << 1));

			// ensure priority
			Assert.That(target.Eval<bool>("1 << 4 < 16"), Is.False);
			Assert.That(target.Eval<bool>("1 << 4 < 17"), Is.True);
		}

		[Test]
		public void Numeric_Logical_And()
		{
			var target = new Interpreter();
			target.Reference(typeof(Convert));

			var a = 0b_1111_1000;
			var b = 0b_0001_1100;
			target.SetVariable("a", a);
			target.SetVariable("b", b);

			Assert.That(target.Eval("a & b"), Is.EqualTo(a & b));
		}

		[Test]
		public void Numeric_Logical_Or()
		{
			var target = new Interpreter();
			target.Reference(typeof(Convert));

			var a = 0b_1111_1000;
			var b = 0b_0001_1100;
			target.SetVariable("a", a);
			target.SetVariable("b", b);

			Assert.That(target.Eval("a | b"), Is.EqualTo(a | b));
		}

		[Test]
		public void Numeric_Logical_Xor()
		{
			var target = new Interpreter();
			target.Reference(typeof(Convert));

			var a = 0b_1111_1000;
			var b = 0b_0001_1100;
			target.SetVariable("a", a);
			target.SetVariable("b", b);

			Assert.That(target.Eval("a ^ b"), Is.EqualTo(a ^ b));
		}

		[Test]
		public void Bitwise_operations_uint_int()
		{
			var target = new Interpreter();

			// ensure we can resolve operators between uint and int
			var x = 0b_1111_1000u;
			target.SetVariable("x", x);

			Assert.That(target.Eval<uint>("~x"), Is.EqualTo(~x));
			Assert.That(target.Eval<uint>("x >> 4"), Is.EqualTo(x >> 4));
			Assert.That(target.Eval<uint>("x << 4"), Is.EqualTo(x << 4));

			Assert.That(target.Eval<uint>("x & 4"), Is.EqualTo(x & 4));
			Assert.That(target.Eval<uint>("x | 4"), Is.EqualTo(x | 4));
			Assert.That(target.Eval<uint>("x ^ 4"), Is.EqualTo(x ^ 4));
		}

		[Test]
		public void Bitwise_operations_mixed_integer_types()
		{
			var target = new Interpreter();

			// operands are promoted like the arithmetic operators, as in C#
			Assert.That(target.Eval("5 & 3L"), Is.EqualTo(5 & 3L));
			Assert.That(target.Eval("5L | 3"), Is.EqualTo(5L | 3));
			Assert.That(target.Eval("5 ^ 3L"), Is.EqualTo(5 ^ 3L));
			Assert.That(target.Eval("5u & 3L"), Is.EqualTo(5u & 3L));
			Assert.That(target.Eval("5ul | 3u"), Is.EqualTo(5ul | 3u));
			Assert.That(target.Eval("5L ^ 3u"), Is.EqualTo(5L ^ 3u));
			Assert.That(target.Eval("4294967296 & 1u"), Is.EqualTo(4294967296 & 1u));

			target.SetVariable("b", (byte)0b_1100);
			target.SetVariable("s", (short)0b_1010);
			target.SetVariable("i", 0b_0110);
			target.SetVariable("l", 0b_0011L);
			target.SetVariable("n", (int?)0b_0101);

			Assert.That(target.Eval("b & s"), Is.EqualTo((byte)0b_1100 & (short)0b_1010));
			Assert.That(target.Parse("b & s").ReturnType, Is.EqualTo(typeof(int)));
			Assert.That(target.Eval("s | l"), Is.EqualTo((short)0b_1010 | 0b_0011L));
			Assert.That(target.Parse("s | l").ReturnType, Is.EqualTo(typeof(long)));
			Assert.That(target.Eval("i ^ l"), Is.EqualTo(0b_0110 ^ 0b_0011L));
			Assert.That(target.Eval("n & l"), Is.EqualTo((int?)0b_0101 & 0b_0011L));
			Assert.That(target.Parse("n & l").ReturnType, Is.EqualTo(typeof(long?)));

			// boolean operands are unchanged
			Assert.That(target.Eval("true & false"), Is.False);
			Assert.That(target.Eval("(bool?)true | false"), Is.EqualTo((bool?)true));
		}

		[Test]
		public void Char_operands_are_promoted_to_numeric_types()
		{
			var target = new Interpreter();

			// char converts implicitly to ushort, int, uint, long, ulong, float, double and decimal, as in C#
			Assert.That(target.Eval("'a' + 'b'"), Is.EqualTo('a' + 'b'));
			Assert.That(target.Eval("'b' - 'a'"), Is.EqualTo('b' - 'a'));
			Assert.That(target.Eval("'a' * 2"), Is.EqualTo('a' * 2));
			Assert.That(target.Eval("1 + 'a'"), Is.EqualTo(1 + 'a'));
			Assert.That(target.Eval("'a' + 1L"), Is.EqualTo('a' + 1L));
			Assert.That(target.Eval("'a' + 1.5"), Is.EqualTo('a' + 1.5));
			Assert.That(target.Eval("'a' & 1"), Is.EqualTo('a' & 1));
			Assert.That(target.Eval("'a' << 1"), Is.EqualTo('a' << 1));
			Assert.That(target.Eval("-'a'"), Is.EqualTo(-'a'));
			Assert.That(target.Eval("~'a'"), Is.EqualTo(~'a'));
			Assert.That(target.Eval("'a' == 97"), Is.True);
			Assert.That(target.Eval("'a' < 98"), Is.True);
			Assert.That(target.Eval("Math.Abs('a')"), Is.EqualTo(Math.Abs('a')));

			target.SetVariable("c", 'x');
			target.SetVariable("n", (char?)'x');

			Assert.That(target.Eval("c - 'a'"), Is.EqualTo('x' - 'a'));
			Assert.That(target.Parse("c - 'a'").ReturnType, Is.EqualTo(typeof(int)));
			Assert.That(target.Eval("n + 1"), Is.EqualTo((char?)'x' + 1));
			Assert.That(target.Parse("n + 1").ReturnType, Is.EqualTo(typeof(int?)));

			// char operations that already worked are unchanged
			Assert.That(target.Eval("c == 'x'"), Is.True);
			Assert.That(target.Eval("'a' < 'b'"), Is.True);
			Assert.That(target.Eval("\"ab\" + c"), Is.EqualTo("abx"));
			Assert.That(target.Eval("\"abc\".IndexOf('b')"), Is.EqualTo(1));
			Assert.That(target.Eval("new string(c, 3)"), Is.EqualTo("xxx"));
		}

		[Test]
		public void Unary_Cast_Operator()
		{
			var target = new Interpreter();

			var x = 51.5;
			target.SetVariable("x", x);

			Assert.That(target.Eval("(int)x"), Is.EqualTo((int)x));
			Assert.That(target.Parse("(int)x").ReturnType, Is.EqualTo(typeof(int)));
			Assert.That(target.Parse("(object)x").ReturnType, Is.EqualTo(typeof(object)));
			Assert.That(target.Eval("(double)84 + 9 *8"), Is.EqualTo((double)84 + 9 * 8));
		}

		[Test]
		public void Numeric_Operators_Priority()
		{
			var target = new Interpreter();

			Assert.That(target.Eval("8 / 2 + 2"), Is.EqualTo(8 / 2 + 2));
			Assert.That(target.Eval("8 + 2 / 2"), Is.EqualTo(8 + 2 / 2));
		}

		[Test]
		public void Typeof_Operator()
		{
			var target = new Interpreter();

			Assert.Throws<ParseException>(() => target.Eval("typeof(int??)"));
			Assert.Throws<ParseException>(() => target.Eval("typeof(string?)"));

			Assert.That(target.Eval("typeof(string)"), Is.EqualTo(typeof(string)));
			Assert.That(target.Eval("typeof(int)"), Is.EqualTo(typeof(int)));
			Assert.That(target.Eval("typeof(int?)"), Is.EqualTo(typeof(int?)));
		}

		[Test]
		public void Typeof_Operator_Arrays()
		{
			var target = new Interpreter();

			Assert.That(target.Eval("typeof(int[])"), Is.EqualTo(typeof(int[])));
			Assert.That(target.Eval("typeof(int?[])"), Is.EqualTo(typeof(int?[])));
			Assert.That(target.Eval("typeof(int?[,,][][,])"), Is.EqualTo(typeof(int?[,,][][,])));
		}

		[Test]
		public void Typeof_Operator_Generics()
		{
			var target = new Interpreter();
			target.Reference(typeof(IEnumerable<>), "IEnumerable");
			target.Reference(typeof(Dictionary<,>), "Dictionary");

			Assert.That(target.Eval("typeof(IEnumerable<int>)"), Is.EqualTo(typeof(IEnumerable<int>)));
			Assert.That(target.Eval("typeof(IEnumerable<IEnumerable<int?[]>>)"), Is.EqualTo(typeof(IEnumerable<IEnumerable<int?[]>>)));
			Assert.That(target.Eval("typeof(IEnumerable<>)"), Is.EqualTo(typeof(IEnumerable<>)));

			Assert.That(target.Eval("typeof(Dictionary<int,string>[,])"), Is.EqualTo(typeof(Dictionary<int, string>[,])));
			Assert.That(target.Eval("typeof(Dictionary<int, IEnumerable<int[]>>)"), Is.EqualTo(typeof(Dictionary<int, IEnumerable<int[]>>)));
			Assert.That(target.Eval("typeof(Dictionary<,>)"), Is.EqualTo(typeof(Dictionary<,>)));
		}

		[Test]
		public void Typeof_Operator_Generics_Arity()
		{
			var target = new Interpreter();
			target.Reference(typeof(Tuple<>));
			target.Reference(typeof(Tuple<,>));
			target.Reference(typeof(Tuple<,,>));
			Assert.That(target.Eval("typeof(Tuple<>)"), Is.EqualTo(typeof(Tuple<>)));
			Assert.That(target.Eval("typeof(Tuple<,>)"), Is.EqualTo(typeof(Tuple<,>)));
			Assert.That(target.Eval("typeof(Tuple<,,>)"), Is.EqualTo(typeof(Tuple<,,>)));
		}

		[Test]
		public void Is_Operator()
		{
			object a = "string value";
			object b = 64;
			var target = new Interpreter()
				.SetVariable("a", a, typeof(object))
				.SetVariable("b", b, typeof(object));

			// ReSharper disable once ConditionIsAlwaysTrueOrFalse
			Assert.That(target.Eval("a is string"), Is.EqualTo(a is string));
			Assert.That(target.Parse("a is string").ReturnType, Is.EqualTo(typeof(bool)));
			// ReSharper disable once ConditionIsAlwaysTrueOrFalse
			Assert.That(target.Eval("b is string"), Is.EqualTo(b is string));
			// ReSharper disable once ConditionIsAlwaysTrueOrFalse
			Assert.That(target.Eval("b is int"), Is.EqualTo(b is int));
		}

		[Test]
		public void Is_Operator_Generics()
		{
			object a = Tuple.Create(1);
			object b = Tuple.Create(1, 2);
			var target = new Interpreter()
				.SetVariable("a", a, typeof(object))
				.SetVariable("b", b, typeof(object));

			target.Reference(typeof(Tuple<>));
			target.Reference(typeof(Tuple<,>));

			Assert.That(target.Eval("a is Tuple<int>"), Is.EqualTo(true));
			Assert.That(target.Parse("a is Tuple<int>").ReturnType, Is.EqualTo(typeof(bool)));
			Assert.That(target.Eval("b is Tuple<int,int>"), Is.EqualTo(true));
		}

		[Test]
		public void As_Operator()
		{
			object a = "string value";
			object b = 64;
			var target = new Interpreter()
				.SetVariable("a", a, typeof(object))
				.SetVariable("b", b, typeof(object));

			// ReSharper disable once TryCastAlwaysSucceeds
			Assert.That(target.Eval("a as string"), Is.EqualTo(a as string));
			Assert.That(target.Parse("a as string").ReturnType, Is.EqualTo(typeof(string)));
			// ReSharper disable once ExpressionIsAlwaysNull
			Assert.That(target.Eval("b as string"), Is.EqualTo(b as string));
			Assert.That(target.Parse("b as string").ReturnType, Is.EqualTo(typeof(string)));
		}

		[Test]
		public void Type_Operators()
		{
			var target = new Interpreter();

			Assert.That(target.Eval("typeof(string) != typeof(int)"), Is.EqualTo(typeof(string) != typeof(int)));
			// ReSharper disable once EqualExpressionComparison
			Assert.That(target.Eval("typeof(string) == typeof(string)"), Is.EqualTo(typeof(string) == typeof(string)));
		}

		[Test]
		public void String_Concatenation()
		{
			var target = new Interpreter();

			Assert.That(target.Eval("\"ciao \" + \"mondo\""), Is.EqualTo("ciao " + "mondo"));
		}

		[Test]
		public void String_Concatenation_with_type_conversion()
		{
			var target = new Interpreter();

			Assert.That(target.Eval("\"ciao \" + 1981"), Is.EqualTo("ciao " + 1981));
			Assert.That(target.Eval("1981 + \"ciao \""), Is.EqualTo(1981 + "ciao "));
		}

		[Test]
		public void String_Concatenation_check_string_method()
		{
			MethodInfo expectedMethod = typeof(string)
				.GetMethod(nameof(String.Concat), new[] {typeof(string), typeof(string)});
            
			Interpreter interpreter = new Interpreter();

			string expressionText = "\"ciao \" + 1981";

			Lambda lambda = interpreter.Parse(expressionText);
            
			MethodCallExpression methodCallExpression = lambda.Expression as MethodCallExpression;

			Assert.That(methodCallExpression, Is.Not.Null);
			Assert.That(methodCallExpression.Method, Is.EqualTo(expectedMethod));
		}

		[Test]
		public void String_Concatenation_with_null()
		{
			Interpreter interpreter = new Interpreter();
			
			string expressionText = "\"ciao \" + null";
			Assert.That(interpreter.Eval(expressionText), Is.EqualTo("ciao "));
			
			Func<String> someFunc = () => null;
			interpreter.SetFunction("someFunc", someFunc);
			expressionText = "\"ciao \" + someFunc()";
			Assert.That(interpreter.Eval(expressionText), Is.EqualTo("ciao "));
			
			Func<Object> someFuncObject = () => null;
			interpreter.SetFunction("someFuncObject", someFuncObject);
			expressionText = "\"ciao \" + someFuncObject()";
			Assert.That(interpreter.Eval(expressionText), Is.EqualTo("ciao "));

			expressionText = "someFunc() + \"123\" + null + \"678\" + someFuncObject()";
			Assert.That(interpreter.Eval(expressionText), Is.EqualTo("123678"));
		}
		
		private class MyClass
		{
			public override string ToString()
			{
				return "MyClassStr";
			}
		}

		private class MyClassNullToString : MyClass
		{
			public override string ToString()
			{
				return null;
			}
		}

		[Test]
		public void String_Concatenation_with_overridden_ToString()
		{
			Interpreter interpreter = new Interpreter()
				.SetVariable("myClass", new MyClass())
				.SetVariable("myClassNullToString", new MyClassNullToString());
		
			Assert.That(interpreter.Eval("\"ciao \" + myClass"), Is.EqualTo("ciao MyClassStr"));
			Assert.That(interpreter.Eval("\"ciao \" + myClassNullToString"), Is.EqualTo("ciao "));
		}

		[Test]
		public void Numeric_Expression()
		{
			var target = new Interpreter();

			Assert.That(target.Eval("8 / (2 + 2)"), Is.EqualTo(8 / (2 + 2)));
			Assert.That(target.Eval(" 58 / (2 * (8 + 2))"), Is.EqualTo(58 / (2 * (8 + 2))));

			Assert.That(target.Eval("-(8 / (2 + 2))"), Is.EqualTo(-(8 / (2 + 2))));
			Assert.That(target.Eval("+(8 / (2 + 2))"), Is.EqualTo(+(8 / (2 + 2))));
		}

		[Test]
		public void Comparison_Operators()
		{
			var target = new Interpreter();

			Assert.That((bool)target.Eval("0 > 3"), Is.False);
			Assert.That((bool)target.Eval("0 >= 3"), Is.False);
			Assert.That((bool)target.Eval("3 < 5"), Is.True);
			Assert.That((bool)target.Eval("3 <= 5"), Is.True);
			Assert.That((bool)target.Eval("5 == 3"), Is.False);
			Assert.That((bool)target.Eval("5 == 5"), Is.True);
			Assert.That((bool)target.Eval("5 >= 5"), Is.True);
			Assert.That((bool)target.Eval("5 <= 5"), Is.True);
			Assert.That((bool)target.Eval("5m >= 5m"), Is.True);
			Assert.That((bool)target.Eval("5f <= 5f"), Is.True);
			Assert.That((bool)target.Eval("5 != 3"), Is.True);
			Assert.That((bool)target.Eval("\"dav\" == \"dav\""), Is.True);
			Assert.That((bool)target.Eval("\"dav\" == \"jack\""), Is.False);
		}

		[Test]
		public void Comparison_Operators_with_different_types()
		{
			var target = new Interpreter();

			Assert.That(target.Eval("3 < 5f"), Is.EqualTo(3 < 5f));
			Assert.That(target.Eval("3f < 5"), Is.EqualTo(3f < 5));
			Assert.That(target.Eval("43 > 5m"), Is.EqualTo(43 > 5m));
			Assert.That(target.Eval("34 == 34m"), Is.EqualTo(34 == 34m));
		}

		[Test]
		public void Assignment_Operator_Equal()
		{
			var x = new TypeWithProperty();

			var target = new Interpreter()
				.SetVariable("x", x);

			// simple assignment
			target.Eval("x.Property1 = 156");
			Assert.That(x.Property1, Is.EqualTo(156));

			// assignment without space
			target.Eval("x.Property1=156");
			Assert.That(x.Property1, Is.EqualTo(156));

			// assignment with many spaces
			target.Eval("x.Property1     =    156");
			Assert.That(x.Property1, Is.EqualTo(156));

			// assignment should return the assigned value
			var returnValue = target.Eval("x.Property1 = 81");
			Assert.That(x.Property1, Is.EqualTo(81));
			Assert.That(returnValue, Is.EqualTo(x.Property1));

			// assignment can be chained
			target.Eval("x.Property1 = x.Property2 = 2014");
			Assert.That(x.Property1, Is.EqualTo(2014));
			Assert.That(x.Property2, Is.EqualTo(x.Property1));

			// assignment can be nested with other operators
			returnValue = target.Eval("x.Property1 = (486 + 4) * 10");
			Assert.That(x.Property1, Is.EqualTo(4900));
			Assert.That(returnValue, Is.EqualTo(x.Property1));

			// right member is not modified
			x.Property2 = 2;
			target.Eval("x.Property1 = x.Property2 * 10");
			Assert.That(x.Property1, Is.EqualTo(20));
			Assert.That(x.Property2, Is.EqualTo(2));
		}

		[Test]
		public void Null_coalescing()
		{
			var interpreter = new Interpreter();
			Assert.That(interpreter.Eval("null ?? null"), Is.Null);
			Assert.That(interpreter.Eval("\"hallo\" ?? null"), Is.EqualTo("hallo"));
			Assert.That(interpreter.Eval("null ?? \"hallo\""), Is.EqualTo("hallo"));

			interpreter.SetVariable("x", null, typeof(string));
			interpreter.SetVariable("y", "hello", typeof(string));
			Assert.That(interpreter.Eval("x ?? null"), Is.Null);
			Assert.That(interpreter.Eval("x ?? \"hallo\""), Is.EqualTo("hallo"));
			Assert.That(interpreter.Eval("y ?? \"hallo\""), Is.EqualTo("hello"));
		}

		[Test]
		public void Null_coalescing_precedence()
		{
			var interpreter = new Interpreter();
			interpreter.SetVariable("x", null, typeof(double?));

			Assert.That(interpreter.Eval("x * 2 ?? 50.5"), Is.EqualTo(50.5));
		}

		[TestCase("nextString() ?? \"z\"", "1")]
		[TestCase("nextNullable() ?? 7", 1)]
		[TestCase("nextNullable() ?? 7.5", 1.0)]
		[TestCase("nextObject() ?? \"z\"", 1)]
		[TestCase("noString() ?? \"z\"", "z")]
		[TestCase("noNullable() ?? 7", 7)]
		[TestCase("noNullable() ?? 7.5", 7.5)]
		[TestCase("\"n\" + nextInt()", "n1")]
		[TestCase("nextInt() + \"n\"", "1n")]
		[TestCase("\"n\" + nextNullable()", "n1")]
		[TestCase("\"n\" + nextObject()", "n1")]
		[TestCase("\"n\" + noNullable()", "n")]
		public void Operand_is_evaluated_once(string expression, object expected)
		{
			var calls = 0;
			var interpreter = new Interpreter();
			interpreter.SetFunction("nextInt", (Func<int>)(() => ++calls));
			interpreter.SetFunction("nextNullable", (Func<int?>)(() => ++calls));
			interpreter.SetFunction("nextObject", (Func<object>)(() => ++calls));
			interpreter.SetFunction("nextString", (Func<string>)(() => (++calls).ToString()));
			interpreter.SetFunction("noNullable", (Func<int?>)(() => { calls++; return null; }));
			interpreter.SetFunction("noString", (Func<string>)(() => { calls++; return null; }));

			var result = interpreter.Eval(expression);

			Assert.That(result, Is.TypeOf(expected.GetType()));
			Assert.That(result, Is.EqualTo(expected));
			Assert.That(calls, Is.EqualTo(1));
		}

		// ReSharper disable once UnusedAutoPropertyAccessor.Local
		private class TypeWithProperty { public int Property1 { get; set; } public int Property2 { get; set; } }

		[Test]
		public void Can_assign_a_parameter()
		{
			var target = new Interpreter();

			var result = target.Eval<int>("x = 5", new Parameter("x", 0));

			Assert.That(result, Is.EqualTo(5));
		}

		[Test]
		public void Cannot_assign_a_variable()
		{
			var target = new Interpreter()
				.SetVariable("x", 0);

			Assert.Throws<ParseException>(() => target.Parse("x = 5"));
		}

		[Test]
		public void Assignment_Operators_can_be_disabled()
		{
			var target = new Interpreter()
				.EnableAssignment(AssignmentOperators.None);

			Assert.That(target.AssignmentOperators, Is.EqualTo(AssignmentOperators.None));

			Assert.Throws<AssignmentOperatorDisabledException>(() => target.Parse("x = 5", new Parameter("x", 0)));
		}

		[Test]
		public void Can_compare_numeric_parameters_of_different_compatible_types()
		{
			var target = new Interpreter();

			double x1 = 5;
			Assert.That(target.Eval("x > 3", new Parameter("x", x1)), Is.EqualTo(true));
			double x2 = 1;
			Assert.That(target.Eval("x > 3", new Parameter("x", x2)), Is.EqualTo(false));
			decimal x3 = 5;
			Assert.That(target.Eval("x > 3", new Parameter("x", x3)), Is.EqualTo(true));
			decimal x4 = 1;
			Assert.That(target.Eval("x > 3", new Parameter("x", x4)), Is.EqualTo(false));
			int x5 = 1;
			double y1 = 10;
			Assert.That(target.Eval("x < y", new Parameter("x", x5), new Parameter("y", y1)), Is.EqualTo(true));
			double x6 = 0;
			Assert.That(target.Eval("x == 0", new Parameter("x", x6)), Is.EqualTo(true));
		}

		[Test]
		public void Can_compare_enum_parameters()
		{
			var target = new Interpreter();

			InterpreterOptions x = InterpreterOptions.CaseInsensitive;
			InterpreterOptions y = InterpreterOptions.CaseInsensitive;

			Assert.That(target.Eval("x == y", new Parameter("x", x), new Parameter("y", y)), Is.EqualTo(x == y));

			y = InterpreterOptions.CommonTypes;
			Assert.That(target.Eval("x != y", new Parameter("x", x), new Parameter("y", y)), Is.EqualTo(x != y));
		}

		public enum ByteEnum : byte { A = 1, B = 2, C = 200 }
		public enum LongEnum : long { A = 1, B = 5000000000 }

		[Test]
		public void Enum_comparison_operators()
		{
			var target = new Interpreter();
			target.Reference(typeof(DayOfWeek));
			target.Reference(typeof(ByteEnum));
			target.Reference(typeof(LongEnum));

			Assert.That(target.Eval("DayOfWeek.Monday < DayOfWeek.Friday"), Is.EqualTo(DayOfWeek.Monday < DayOfWeek.Friday));
			Assert.That(target.Eval("DayOfWeek.Monday > DayOfWeek.Friday"), Is.EqualTo(DayOfWeek.Monday > DayOfWeek.Friday));
			Assert.That(target.Eval("DayOfWeek.Friday <= DayOfWeek.Friday"), Is.EqualTo(true));
			Assert.That(target.Eval("DayOfWeek.Monday >= DayOfWeek.Friday"), Is.EqualTo(false));
			Assert.That(target.Eval("ByteEnum.C > ByteEnum.B"), Is.EqualTo(true));
			Assert.That(target.Eval("LongEnum.B > LongEnum.A"), Is.EqualTo(true));

			var x = DayOfWeek.Monday;
			DayOfWeek? y = DayOfWeek.Friday;
			DayOfWeek? n = null;
			Assert.That(target.Eval("x < y", new Parameter("x", x), new Parameter("y", typeof(DayOfWeek?), y)), Is.EqualTo(true));
			Assert.That(target.Eval("x >= y", new Parameter("x", x), new Parameter("y", typeof(DayOfWeek?), y)), Is.EqualTo(false));
			Assert.That(target.Eval("x < n", new Parameter("x", x), new Parameter("n", typeof(DayOfWeek?), n)), Is.EqualTo(false));

			// different enum types can't be compared
			Assert.Throws<ParseException>(() => target.Eval("DayOfWeek.Monday < ByteEnum.A"));
		}

		[Test]
		public void Enum_logical_operators()
		{
			var target = new Interpreter();
			target.Reference(typeof(DayOfWeek));
			target.Reference(typeof(ByteEnum));

			Assert.That(target.Eval("DayOfWeek.Monday ^ DayOfWeek.Friday"), Is.EqualTo(DayOfWeek.Monday ^ DayOfWeek.Friday));
			Assert.That(target.Eval("ByteEnum.A ^ ByteEnum.C"), Is.EqualTo(ByteEnum.A ^ ByteEnum.C));
			Assert.That(target.Eval("ByteEnum.A | ByteEnum.B"), Is.EqualTo(ByteEnum.A | ByteEnum.B));

			DayOfWeek? y = DayOfWeek.Friday;
			var parameters = new[] { new Parameter("x", DayOfWeek.Monday), new Parameter("y", typeof(DayOfWeek?), y) };
			Assert.That(target.Parse("x & y", parameters).ReturnType, Is.EqualTo(typeof(DayOfWeek?)));
			Assert.That(target.Eval("x & y", parameters), Is.EqualTo(DayOfWeek.Monday & y));
			Assert.That(target.Eval("x | y", parameters), Is.EqualTo(DayOfWeek.Monday | y));
			Assert.That(target.Eval("x ^ y", parameters), Is.EqualTo(DayOfWeek.Monday ^ y));
		}

		[Test]
		public void Enum_and_literal_zero()
		{
			var target = new Interpreter();
			target.Reference(typeof(DayOfWeek));
			target.Reference(typeof(ByteEnum));

			Assert.That(target.Eval("DayOfWeek.Sunday == 0"), Is.EqualTo(true));
			Assert.That(target.Eval("0 != DayOfWeek.Sunday"), Is.EqualTo(false));
			Assert.That(target.Eval("DayOfWeek.Friday > 0"), Is.EqualTo(true));
			Assert.That(target.Eval("0 >= DayOfWeek.Friday"), Is.EqualTo(false));
			Assert.That(target.Eval("(ByteEnum.C & ByteEnum.A) != 0"), Is.EqualTo((ByteEnum.C & ByteEnum.A) != 0));
			Assert.That(target.Eval("(ByteEnum.A & ByteEnum.A) != 0"), Is.EqualTo(true));
			Assert.That(target.Eval("ByteEnum.A | 0"), Is.EqualTo(ByteEnum.A));
			Assert.That(target.Eval("0 & ByteEnum.A"), Is.EqualTo((ByteEnum)0));

			var parameters = new[]
			{
				new Parameter("n", typeof(DayOfWeek?), null),
				new Parameter("s", typeof(DayOfWeek?), DayOfWeek.Sunday),
				new Parameter("i", 0)
			};
			Assert.That(target.Eval("n == 0", parameters), Is.EqualTo(false));
			Assert.That(target.Eval("n != 0", parameters), Is.EqualTo(true));
			Assert.That(target.Eval("s == 0", parameters), Is.EqualTo(true));

			// only the literal zero converts to an enum
			Assert.Throws<ParseException>(() => target.Eval("DayOfWeek.Monday == 1"));
			Assert.Throws<ParseException>(() => target.Eval("s == i", parameters));
		}

		[Test]
		public void Enum_addition_and_subtraction()
		{
			var target = new Interpreter();
			target.Reference(typeof(DayOfWeek));
			target.Reference(typeof(ByteEnum));
			target.Reference(typeof(LongEnum));

			Assert.That(target.Eval("DayOfWeek.Monday + 1"), Is.EqualTo(DayOfWeek.Tuesday));
			Assert.That(target.Eval("2 + DayOfWeek.Monday"), Is.EqualTo(DayOfWeek.Wednesday));
			Assert.That(target.Eval("DayOfWeek.Friday - 1"), Is.EqualTo(DayOfWeek.Thursday));
			Assert.That(target.Eval("DayOfWeek.Friday - DayOfWeek.Monday"), Is.EqualTo(4));
			Assert.That(target.Parse("DayOfWeek.Friday - DayOfWeek.Monday").ReturnType, Is.EqualTo(typeof(int)));

			// the integer operand converts to the underlying type, and the result wraps like in C#
			Assert.That(target.Eval("ByteEnum.C + 100"), Is.EqualTo(unchecked(ByteEnum.C + 100)));
			Assert.That(target.Eval("ByteEnum.A - ByteEnum.B"), Is.EqualTo(unchecked(ByteEnum.A - ByteEnum.B)));
			Assert.That(target.Parse("ByteEnum.A - ByteEnum.B").ReturnType, Is.EqualTo(typeof(byte)));
			Assert.That(target.Eval("LongEnum.A + 4999999999"), Is.EqualTo(LongEnum.B));

			var parameters = new[] { new Parameter("d", DayOfWeek.Monday), new Parameter("i", 3), new Parameter("n", typeof(int?), 2) };
			Assert.That(target.Eval("d + i", parameters), Is.EqualTo(DayOfWeek.Thursday));
			Assert.That(target.Eval("i + d", parameters), Is.EqualTo(DayOfWeek.Thursday));
			Assert.That(target.Parse("d + n", parameters).ReturnType, Is.EqualTo(typeof(DayOfWeek?)));
			Assert.That(target.Eval("d + n", parameters), Is.EqualTo(DayOfWeek.Wednesday));

			// no conversion to the underlying type, or two enum operands
			Assert.Throws<ParseException>(() => target.Eval("ByteEnum.A + 256"));
			Assert.Throws<ParseException>(() => target.Eval("DayOfWeek.Monday + 1L"));
			Assert.Throws<ParseException>(() => target.Eval("DayOfWeek.Monday + DayOfWeek.Monday"));
			Assert.Throws<ParseException>(() => target.Eval("1 - DayOfWeek.Monday"));
		}

		[Test]
		public void Enum_bitwise_complement()
		{
			var target = new Interpreter();
			target.Reference(typeof(DayOfWeek));
			target.Reference(typeof(ByteEnum));
			target.Reference(typeof(LongEnum));

			// ~E returns E, like in C#
			Assert.That(target.Parse("~DayOfWeek.Monday").ReturnType, Is.EqualTo(typeof(DayOfWeek)));
			Assert.That(target.Eval("~DayOfWeek.Monday"), Is.EqualTo(~DayOfWeek.Monday));
			Assert.That(target.Parse("~ByteEnum.A").ReturnType, Is.EqualTo(typeof(ByteEnum)));
			Assert.That(target.Eval("~ByteEnum.A"), Is.EqualTo(~ByteEnum.A));
			Assert.That(target.Eval("~LongEnum.B"), Is.EqualTo(~LongEnum.B));
			Assert.That(target.Eval("~~DayOfWeek.Friday"), Is.EqualTo(DayOfWeek.Friday));
			Assert.That(target.Eval("ByteEnum.C & ~ByteEnum.B"), Is.EqualTo(ByteEnum.C & ~ByteEnum.B));

			DayOfWeek? y = DayOfWeek.Friday;
			DayOfWeek? n = null;
			var parameters = new[] { new Parameter("y", typeof(DayOfWeek?), y), new Parameter("n", typeof(DayOfWeek?), n) };
			Assert.That(target.Parse("~y", parameters).ReturnType, Is.EqualTo(typeof(DayOfWeek?)));
			Assert.That(target.Eval("~y", parameters), Is.EqualTo(~y));
			Assert.That(target.Eval("~n", parameters), Is.Null);
		}

		[Test]
		public void Conditional_Operators()
		{
			var target = new Interpreter();

			Assert.That((bool)target.Eval("0 > 3 || true"), Is.True);
			Assert.That((bool)target.Eval("0 > 3 && 4 < 6"), Is.False);
		}

		[Test]
		public void Logical_ExclusiveOr()
		{
			var target = new Interpreter();
			Assert.That((bool)target.Eval("true ^ false"), Is.True);
			Assert.That((bool)target.Eval("false ^ true"), Is.True);
			Assert.That((bool)target.Eval("true ^ true"), Is.False);
			Assert.That((bool)target.Eval("false ^ false"), Is.False);

			Assert.That(target.Eval("1 ^ 3"), Is.EqualTo(2));
			Assert.That(target.Eval("1 ^ 2"), Is.EqualTo(3));
		}

		[Test]
		public void Conditional_And()
		{
			var target = new Interpreter();
			Assert.That((bool)target.Eval("true && false"), Is.False);
			Assert.That((bool)target.Eval("false && true"), Is.False);
			Assert.That((bool)target.Eval("true && true"), Is.True);
			Assert.That((bool)target.Eval("false && false"), Is.False);
		}

		[Test]
		public void Logical_And()
		{
			var target = new Interpreter();
			Assert.That((bool)target.Eval("true & false"), Is.False);
			Assert.That((bool)target.Eval("false & true"), Is.False);
			Assert.That((bool)target.Eval("true & true"), Is.True);
			Assert.That((bool)target.Eval("false & false"), Is.False);

			Assert.That(target.Eval("1 & 3"), Is.EqualTo(1));
			Assert.That(target.Eval("1 & 2"), Is.EqualTo(0));
		}

		[Test]
		public void Conditional_Or()
		{
			var target = new Interpreter();
			Assert.That((bool)target.Eval("true || false"), Is.True);
			Assert.That((bool)target.Eval("false || true"), Is.True);
			Assert.That((bool)target.Eval("true || true"), Is.True);
			Assert.That((bool)target.Eval("false || false"), Is.False);
		}

		[Test]
		public void Logical_Or()
		{
			var target = new Interpreter();
			Assert.That((bool)target.Eval("true | false"), Is.True);
			Assert.That((bool)target.Eval("false | true"), Is.True);
			Assert.That((bool)target.Eval("true | true"), Is.True);
			Assert.That((bool)target.Eval("false | false"), Is.False);

			Assert.That(target.Eval("1 | 3"), Is.EqualTo(3));
			Assert.That(target.Eval("1 | 2"), Is.EqualTo(3));
		}

		[Test]
		public void Operators_Precedence()
		{
			// Precedence:
			// &, ^, |, &&, ||
			// From: https://docs.microsoft.com/en-us/dotnet/csharp/language-reference/operators/

			var target = new Interpreter();
			Assert.That(target.Eval("false ^ false | true & true"), Is.EqualTo(false ^ false | true & true));
			Assert.That(target.Eval("false & false ^ false | true"), Is.EqualTo(false & false ^ false | true));
			Assert.That(target.Eval("true ^ true & false"), Is.EqualTo(true ^ true & false));
			Assert.That(target.Eval("true ^ true && false"), Is.EqualTo(true ^ true && false));
		}

		[Test]
		public void If_Operators()
		{
			var target = new Interpreter();

			// ReSharper disable once UnreachableCode
			Assert.That(target.Eval("10 > 3 ? \"yes\" : \"no\""), Is.EqualTo(10 > 3 ? "yes" : "no"));
			// ReSharper disable once UnreachableCode
			Assert.That(target.Eval("10 < 3 ? \"yes\" : \"no\""), Is.EqualTo(10 < 3 ? "yes" : "no"));
		}

		[Test]
		public void Operator_LessGreater_Is_Not_Supported()
		{
			var target = new Interpreter();

			Assert.Throws<ParseException>(() => target.Parse("5 <> 4"));
		}

		[Test]
		public void Implicit_conversion_operator_for_lambda()
		{
			var target = new Interpreter()
				.SetVariable("x", new TypeWithImplicitConversion(10));

			var func = target.ParseAsDelegate<Func<int>>("x");
			var val = func();

			Assert.That(val, Is.EqualTo(10));
		}

		private struct TypeWithImplicitConversion
		{
			private int _value;

			public TypeWithImplicitConversion(byte value)
			{
				_value = value;
			}

			public static implicit operator int(TypeWithImplicitConversion d)
			{
				return d._value;
			}
		}

		[Test]
		public void Can_use_overloaded_operators_on_struct()
		{
			var target = new Interpreter();

			var x = new StructWithOverloadedBinaryOperators(3);
			target.SetVariable("x", x);

			var y = "5";
			Assert.That(x == y, Is.False);
			Assert.That(target.Eval<bool>("x == y", new Parameter("y", y)), Is.False);

			y = "3";
			Assert.That(x == y, Is.True);
			Assert.That(target.Eval<bool>("x == y", new Parameter("y", y)), Is.True);

			Assert.That(target.Eval<bool>("x == \"4\""), Is.False);
			Assert.That(target.Eval<bool>("x == \"3\""), Is.True);

			Assert.That(!x == "-3", Is.True);
			Assert.That(target.Eval<bool>("!x == \"-3\""), Is.True);

			var z = new StructWithOverloadedBinaryOperators(10);
			Assert.That((x + z) == "13", Is.True);
			Assert.That(target.Eval<bool>("(x + z) == \"13\"", new Parameter("z", z)), Is.True);
		}

		private struct StructWithOverloadedBinaryOperators
		{
			private readonly int _value;

			public StructWithOverloadedBinaryOperators(int value)
			{
				_value = value;
			}

			public static bool operator ==(StructWithOverloadedBinaryOperators instance, string value)
			{
				return instance._value.ToString(CultureInfo.InvariantCulture).Equals(value);
			}

			public static bool operator !=(StructWithOverloadedBinaryOperators instance, string value)
			{
				return !instance._value.ToString(CultureInfo.InvariantCulture).Equals(value);
			}

			public static StructWithOverloadedBinaryOperators operator +(StructWithOverloadedBinaryOperators left, StructWithOverloadedBinaryOperators right)
			{
				return new StructWithOverloadedBinaryOperators(left._value + right._value);
			}

			public static StructWithOverloadedBinaryOperators operator !(StructWithOverloadedBinaryOperators instance)
			{
				return new StructWithOverloadedBinaryOperators(-instance._value);
			}

			public override bool Equals(object obj)
			{
				if (obj == null)
					return false;
				if (obj is StructWithOverloadedBinaryOperators)
				{
					return _value.Equals(((StructWithOverloadedBinaryOperators)obj)._value);
				}
				return base.Equals(obj);
			}

			public override int GetHashCode()
			{
				return _value.GetHashCode();
			}
		}

		[Test]
		public void Can_use_overloaded_operators_on_class()
		{
			var target = new Interpreter();

			var x = new ClassWithOverloadedBinaryOperators(3);
			target.SetVariable("x", x);

			string y = "5";
			Assert.That(x == y, Is.False);
			Assert.That(target.Eval<bool>("x == y", new Parameter("y", y)), Is.False);

			y = "3";
			Assert.That(x == y, Is.True);
			Assert.That(target.Eval<bool>("x == y", new Parameter("y", y)), Is.True);

			Assert.That(target.Eval<bool>("x == \"4\""), Is.False);
			Assert.That(target.Eval<bool>("x == \"3\""), Is.True);

			Assert.That(!x == "-3", Is.True);
			Assert.That(target.Eval<bool>("!x == \"-3\""), Is.True);

			var z = new ClassWithOverloadedBinaryOperators(10);
			Assert.That((x + z) == "13", Is.True);
			Assert.That(target.Eval<bool>("(x + z) == \"13\"", new Parameter("z", z)), Is.True);
		}

		private class ClassWithOverloadedBinaryOperators
		{
			private readonly int _value;

			public ClassWithOverloadedBinaryOperators(int value)
			{
				_value = value;
			}

			public static bool operator ==(ClassWithOverloadedBinaryOperators instance, string value)
			{
				return ReferenceEquals(instance, null) == false
				       && instance._value.ToString(CultureInfo.InvariantCulture).Equals(value);
			}

			public static bool operator !=(ClassWithOverloadedBinaryOperators instance, string value)
			{
				if (ReferenceEquals(instance, null))
					return value != null;

				return !instance._value.ToString(CultureInfo.InvariantCulture).Equals(value);
			}

			public static ClassWithOverloadedBinaryOperators operator +(ClassWithOverloadedBinaryOperators left, ClassWithOverloadedBinaryOperators right)
			{
				return new ClassWithOverloadedBinaryOperators(left._value + right._value);
			}

			public static ClassWithOverloadedBinaryOperators operator !(ClassWithOverloadedBinaryOperators instance)
			{
				return new ClassWithOverloadedBinaryOperators(-instance._value);
			}

			public static ClassWithOverloadedBinaryOperators operator *(ClassWithOverloadedBinaryOperators left, int right)
			{
				return new ClassWithOverloadedBinaryOperators(left._value * right);
			}

			public static ClassWithOverloadedBinaryOperators operator *(int left, ClassWithOverloadedBinaryOperators right)
			{
				return new ClassWithOverloadedBinaryOperators(left * right._value);
			}

			public override bool Equals(object obj)
			{
				if (obj == null)
					return false;
				var operators = obj as ClassWithOverloadedBinaryOperators;
				return operators != null ? _value.Equals(operators._value) : base.Equals(obj);
			}

			public override int GetHashCode()
			{
				return _value.GetHashCode();
			}
		}

		private class DerivedClassWithOverloadedBinaryOperators : ClassWithOverloadedBinaryOperators
		{
			public DerivedClassWithOverloadedBinaryOperators(int value) : base(value)
			{
			}
		}

		[Test]
		public void Can_use_overloaded_operators_on_derived_class()
		{
			var target = new Interpreter();

			var x = new DerivedClassWithOverloadedBinaryOperators(3);
			target.SetVariable("x", x);

			string y = "5";
			Assert.That(x == y, Is.False);
			Assert.That(target.Eval<bool>("x == y", new Parameter("y", y)), Is.False);

			y = "3";
			Assert.That(x == y, Is.True);
			Assert.That(target.Eval<bool>("x == y", new Parameter("y", y)), Is.True);

			Assert.That(target.Eval<bool>("x == \"4\""), Is.False);
			Assert.That(target.Eval<bool>("x == \"3\""), Is.True);

			Assert.That(!x == "-3", Is.True);
			Assert.That(target.Eval<bool>("!x == \"-3\""), Is.True);

			var z = new DerivedClassWithOverloadedBinaryOperators(10);
			Assert.That((x + z) == "13", Is.True);
			Assert.That(target.Eval<bool>("(x + z) == \"13\"", new Parameter("z", z)), Is.True);

			Assert.That((x * 4) == "12", Is.True);
			Assert.That(target.Eval<bool>("(x * 4) == \"12\""), Is.True);

			// ensure a user defined operator can be found if it's on the right side operand's type
			Assert.That((4 * x) == "12", Is.True);
			Assert.That(target.Eval<bool>("(4 * x) == \"12\""), Is.True);
		}

		[Test]
		public void Can_mix_overloaded_operators()
		{
			var target = new Interpreter();

			var x = new ClassWithOverloadedBinaryOperators(3);
			target.SetVariable("x", x);

			// ensure we don't trigger an ambiguous operator exception
			var z = new DerivedClassWithOverloadedBinaryOperators(10);
			Assert.That((x + z) == "13", Is.True);
			Assert.That(target.Eval<bool>("(x + z) == \"13\"", new Parameter("z", z)), Is.True);
		}

		[TestCase("m < \"60\"", true)]
		[TestCase("m <= \"50\"", true)]
		[TestCase("m > \"40\"", true)]
		[TestCase("m >= \"50\"", true)]
		[TestCase("\"40\" < m", true)]
		[TestCase("\"50\" <= m", true)]
		[TestCase("\"60\" > m", true)]
		[TestCase("\"50\" >= m", true)]
		public void Can_use_string_relational_operators_on_custom_type(string expression, bool expected)
		{
			var target = new Interpreter()
				.SetVariable("m", new MoneyWithStringRelationalOperators(50));

			Assert.That(target.Eval<bool>(expression), Is.EqualTo(expected));
		}

		[TestCase("m < \"60\"", true)]
		[TestCase("m <= \"50\"", true)]
		[TestCase("m > \"40\"", true)]
		[TestCase("m >= \"50\"", true)]
		[TestCase("\"40\" < m", true)]
		[TestCase("\"50\" <= m", true)]
		[TestCase("\"60\" > m", true)]
		[TestCase("\"50\" >= m", true)]
		public void Can_use_implicit_conversion_fallback_for_string_relational_operators_on_custom_type(string expression, bool expected)
		{
			var target = new Interpreter()
				.SetVariable("m", new MoneyWithImplicitConversionOnlyRelationalOperators(50));

			Assert.That(target.Eval<bool>(expression), Is.EqualTo(expected));
		}

		[TestCase("m == \"50\"", true)]
		[TestCase("m != \"10\"", true)]
		[TestCase("\"50\" == m", true)]
		[TestCase("\"10\" != m", true)]
		public void Can_use_string_equality_operators_on_custom_type(string expression, bool expected)
		{
			var target = new Interpreter()
				.SetVariable("m", new MoneyWithStringRelationalOperators(50));

			Assert.That(target.Eval<bool>(expression), Is.EqualTo(expected));
		}

		private sealed class MoneyWithStringRelationalOperators
		{
			private readonly decimal _amount;

			public MoneyWithStringRelationalOperators(decimal amount)
			{
				_amount = amount;
			}

			public static implicit operator MoneyWithStringRelationalOperators(string value)
			{
				return new MoneyWithStringRelationalOperators(decimal.Parse(value));
			}

			public static bool operator <(MoneyWithStringRelationalOperators left, string right)
			{
				return left._amount < decimal.Parse(right);
			}

			public static bool operator >(MoneyWithStringRelationalOperators left, string right)
			{
				return left._amount > decimal.Parse(right);
			}

			public static bool operator <=(MoneyWithStringRelationalOperators left, string right)
			{
				return left._amount <= decimal.Parse(right);
			}

			public static bool operator >=(MoneyWithStringRelationalOperators left, string right)
			{
				return left._amount >= decimal.Parse(right);
			}

			public static bool operator <(string left, MoneyWithStringRelationalOperators right)
			{
				return decimal.Parse(left) < right._amount;
			}

			public static bool operator >(string left, MoneyWithStringRelationalOperators right)
			{
				return decimal.Parse(left) > right._amount;
			}

			public static bool operator <=(string left, MoneyWithStringRelationalOperators right)
			{
				return decimal.Parse(left) <= right._amount;
			}

			public static bool operator >=(string left, MoneyWithStringRelationalOperators right)
			{
				return decimal.Parse(left) >= right._amount;
			}

			public static bool operator ==(MoneyWithStringRelationalOperators left, string right)
			{
				return !ReferenceEquals(left, null) && left._amount == decimal.Parse(right);
			}

			public static bool operator !=(MoneyWithStringRelationalOperators left, string right)
			{
				return !(left == right);
			}

			public static bool operator ==(string left, MoneyWithStringRelationalOperators right)
			{
				return !ReferenceEquals(right, null) && decimal.Parse(left) == right._amount;
			}

			public static bool operator !=(string left, MoneyWithStringRelationalOperators right)
			{
				return !(left == right);
			}

			public override bool Equals(object obj)
			{
				var money = obj as MoneyWithStringRelationalOperators;
				return money != null && _amount == money._amount;
			}

			public override int GetHashCode()
			{
				return _amount.GetHashCode();
			}
		}

		private sealed class MoneyWithImplicitConversionOnlyRelationalOperators
		{
			private readonly decimal _amount;

			public MoneyWithImplicitConversionOnlyRelationalOperators(decimal amount)
			{
				_amount = amount;
			}

			public static implicit operator MoneyWithImplicitConversionOnlyRelationalOperators(string value)
			{
				return new MoneyWithImplicitConversionOnlyRelationalOperators(decimal.Parse(value));
			}

			public static bool operator <(MoneyWithImplicitConversionOnlyRelationalOperators left, string right)
			{
				return left._amount < decimal.Parse(right);
			}

			public static bool operator >(MoneyWithImplicitConversionOnlyRelationalOperators left, string right)
			{
				return left._amount > decimal.Parse(right);
			}

			public static bool operator <=(MoneyWithImplicitConversionOnlyRelationalOperators left, string right)
			{
				return left._amount <= decimal.Parse(right);
			}

			public static bool operator >=(MoneyWithImplicitConversionOnlyRelationalOperators left, string right)
			{
				return left._amount >= decimal.Parse(right);
			}

			public static bool operator <(MoneyWithImplicitConversionOnlyRelationalOperators left, MoneyWithImplicitConversionOnlyRelationalOperators right)
			{
				return left._amount < right._amount;
			}

			public static bool operator >(MoneyWithImplicitConversionOnlyRelationalOperators left, MoneyWithImplicitConversionOnlyRelationalOperators right)
			{
				return left._amount > right._amount;
			}

			public static bool operator <=(MoneyWithImplicitConversionOnlyRelationalOperators left, MoneyWithImplicitConversionOnlyRelationalOperators right)
			{
				return left._amount <= right._amount;
			}

			public static bool operator >=(MoneyWithImplicitConversionOnlyRelationalOperators left, MoneyWithImplicitConversionOnlyRelationalOperators right)
			{
				return left._amount >= right._amount;
			}

			public override bool Equals(object obj)
			{
				var money = obj as MoneyWithImplicitConversionOnlyRelationalOperators;
				return money != null && _amount == money._amount;
			}

			public override int GetHashCode()
			{
				return _amount.GetHashCode();
			}
		}


		[Test]
		public void Throw_an_exception_if_a_custom_type_doesnt_define_equal_operator()
		{
			var target = new Interpreter();

			var x = new TypeWithoutOverloadedBinaryOperators(3);
			target.SetVariable("x", x);

			var y = "5";

			var ex = Assert.Throws<ParseException>(() => target.Parse("x == y", new Parameter("y", y)));
			Assert.That(ex.InnerException, Is.InstanceOf<InvalidOperationException>());
		}

		[Test]
		public void Throw_an_exception_if_a_custom_type_doesnt_define_plus_operator()
		{
			var target = new Interpreter();

			var x = new TypeWithoutOverloadedBinaryOperators(3);
			target.SetVariable("x", x);

			var y = 5;

			var ex = Assert.Throws<ParseException>(() => target.Parse("x + y", new Parameter("y", y)));
			Assert.That(ex.InnerException, Is.InstanceOf<InvalidOperationException>());
		}

		[Test]
		public void Throw_an_exception_if_a_custom_type_doesnt_define_not_operator()
		{
			var target = new Interpreter();

			var x = new TypeWithoutOverloadedBinaryOperators(3);
			target.SetVariable("x", x);

			var ex = Assert.Throws<ParseException>(() => target.Parse("!x"));
			Assert.That(ex.InnerException, Is.InstanceOf<InvalidOperationException>());
		}

		private struct TypeWithoutOverloadedBinaryOperators
		{
			// ReSharper disable once UnusedParameter.Local
			public TypeWithoutOverloadedBinaryOperators(int value)
			{
			}
		}
	}
}
