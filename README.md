# Dynamic Expresso

[![NuGet version](https://img.shields.io/nuget/v/DynamicExpresso.Core.svg)](https://www.nuget.org/packages/DynamicExpresso.Core/)
[![.NET CI](https://github.com/dynamicexpresso/DynamicExpresso/actions/workflows/ci.yml/badge.svg)](https://github.com/dynamicexpresso/DynamicExpresso/actions/workflows/ci.yml)

Dynamic Expresso is a .NET library that evaluates expressions written in a subset of C#.
It parses an expression into a .NET expression tree. You can evaluate it immediately,
reuse it with different inputs, or pass it to a LINQ provider.

The library targets .NET Standard 2.0. CI runs tests on .NET 8, 9, 10 and .NET Framework 4.6.2.

![Dynamic Expresso workflow](https://raw.githubusercontent.com/dynamicexpresso/DynamicExpresso/main/docs/workflow.png)

## Live demo

[Try Dynamic Expresso in your browser](https://dynamicexpresso.github.io/DynamicExpresso/).

Blazor WebAssembly is a promising option for evaluating expressions directly
in the browser. The [Web Shell sample](sample/DynamicExpressoWebShell/README.md)
uses the standard NuGet package with trimming disabled so that members accessed
by reflection remain available. Browser support hasn't been tested extensively,
so verify the expressions you rely on in your published app.

## Quick start

Install [DynamicExpresso.Core](https://www.nuget.org/packages/DynamicExpresso.Core/) from NuGet:

```sh
dotnet add package DynamicExpresso.Core
```

Import the `DynamicExpresso` namespace and evaluate an expression:

```csharp
using DynamicExpresso;

var interpreter = new Interpreter();
var result = interpreter.Eval<int>("8 / 2 + 2"); // 6
```

Use a variable for a value that stays the same and a parameter for a value that changes between calls:

```csharp
var interpreter = new Interpreter().SetVariable("threshold", 4);
Lambda aboveThreshold = interpreter.Parse("x > threshold", new Parameter("x", typeof(int)));
var first = aboveThreshold.Invoke(5);  // true
var second = aboveThreshold.Invoke(3); // false
```

You can also turn an expression into a delegate for a LINQ query:

```csharp
var prices = new[] { 5, 8, 6, 2 };
var predicate = new Interpreter().ParseAsDelegate<Func<int, bool>>("price > 5", "price");
var count = prices.Count(predicate); // 2
```

## Features

- [C# expression syntax and operators](#syntax-and-operators), including conditional access and null coalescing
- Variables, parameters, custom functions and additional .NET types
- [Delegates](#generate-dynamic-delegates) and [expression trees](#generate-lambda-expressions) for LINQ queries
- Extension methods, `params` arrays and generic methods with inferred type arguments
- Partial support for dynamic objects, including `ExpandoObject` and `DynamicObject`
- Optional [lambda syntax](#lambda-expressions) and [case-insensitive lookup](#case-sensitivity)
- [Identifier detection](#identifier-detection) before parsing

Dynamic Expresso is open source under the [MIT license](https://github.com/dynamicexpresso/DynamicExpresso/blob/main/LICENSE).
The examples below use NUnit assertions to show expected results.

### Return value

An expression can return a value or call a method that returns `void`.
Use `Eval<T>` to specify the expected return type:

```csharp
var target = new Interpreter();
double result = target.Eval<double>("Math.Pow(x, y) + 5",
    new Parameter("x", 10.0),
    new Parameter("y", 2.0));

Assert.That(result, Is.EqualTo(105.0));
```

To inspect the inferred return type without evaluating the expression, use
`target.Parse("Math.Pow(10, 2)").ReturnType`.

### Variables

Use `Interpreter.SetVariable` to make a value available by name:

```csharp
var target = new Interpreter().SetVariable("myVar", 23);

Assert.That(target.Eval("myVar"), Is.EqualTo(23));
```

Variables can hold primitive values, instances of custom types, delegates, arrays or collections.

Use `Interpreter.SetFunction` to expose a delegate as a named function:

```csharp
Func<double, double, double> pow = (x, y) => Math.Pow(x, y);
var target = new Interpreter().SetFunction("pow", pow);

Assert.That(target.Eval("pow(3, 2)"), Is.EqualTo(9.0));
```

Use `Interpreter.SetExpression` to bind a name to a `System.Linq.Expressions.Expression`.

### Parameters

Parsed expressions can accept one or more parameters:

```csharp
var interpreter = new Interpreter();

var parameters = new[] {
	new Parameter("x", 23),
	new Parameter("y", 7)
};

Assert.That(interpreter.Eval("x + y", parameters), Is.EqualTo(30));
```

Parameters can be primitive types or custom types. You can parse an expression once and invoke it multiple times with different parameter values:

```csharp
var target = new Interpreter();

var parameters = new[] {
	new Parameter("x", typeof(int)),
	new Parameter("y", typeof(int))
};

var myFunc = target.Parse("x + y", parameters);

Assert.That(myFunc.Invoke(23, 7), Is.EqualTo(30));
Assert.That(myFunc.Invoke(32, -2), Is.EqualTo(30));
```

### Special identifiers

If a variable or parameter is named `this`, you can refer to its members without the `this.` prefix.

```csharp
var target = new Interpreter();

// 'this' is treated as a special identifier and can be accessed implicitly
target.SetVariable("this", new { Name = "John" });

// explicit context reference via 'this' variable
Assert.That(target.Eval("this.Name"), Is.EqualTo("John"));

// 'this' variable is referenced implicitly
Assert.That(target.Eval("Name"), Is.EqualTo("John"));
```

### Built-in types and custom types

With the default options, the following types and aliases are available:

```text
Object object    Boolean bool    Char char       String string
SByte sbyte      Byte byte       Int16 short     UInt16 ushort
Int32 int        UInt32 uint     Int64 long      UInt64 ulong
Single float     Double double   Decimal decimal
DateTime         TimeSpan        Guid
Math             Convert         Enumerable
```

Use `Interpreter.Reference` to make another .NET type available by name:

```csharp
var target = new Interpreter().Reference(typeof(Uri));

Assert.That(target.Eval("typeof(Uri)"), Is.EqualTo(typeof(Uri)));
Assert.That(target.Eval("Uri.UriSchemeHttp"), Is.EqualTo(Uri.UriSchemeHttp));
```

### Generate dynamic delegates

Use `Interpreter.ParseAsDelegate<TDelegate>` when you know the parameter and return types
at compile time. This example creates a `Func<Customer, bool>` predicate for `Enumerable.Where`.

```csharp
class Customer
{
	public string Name { get; set; }
	public int Age { get; set; }
	public char Gender { get; set; }
}

[Test]
public void Linq_Where()
{
	var customers = new List<Customer> {
		new Customer() { Name = "David", Age = 31, Gender = 'M' },
		new Customer() { Name = "Mary", Age = 29, Gender = 'F' },
		new Customer() { Name = "Jack", Age = 2, Gender = 'M' },
		new Customer() { Name = "Marta", Age = 1, Gender = 'F' },
		new Customer() { Name = "Moses", Age = 120, Gender = 'M' },
	};

	string whereExpression = "customer.Age > 18 && customer.Gender == 'F'";

	var interpreter = new Interpreter();
	Func<Customer, bool> dynamicWhere = interpreter.ParseAsDelegate<Func<Customer, bool>>(whereExpression, "customer");

	Assert.That(customers.Where(dynamicWhere).Count(), Is.EqualTo(1));
}
```
### Generate lambda expressions

Use `Interpreter.ParseAsExpression<TDelegate>` to build an `Expression<TDelegate>`
rather than a compiled delegate. For example, `Queryable.Where` accepts an expression
tree that a LINQ provider such as Entity Framework can inspect and translate.

```csharp
class Customer
{
	public string Name { get; set; }
	public int Age { get; set; }
	public char Gender { get; set; }
}

[Test]
public void Linq_Queryable_Expression_Where()
{
	IQueryable<Customer> customers = (new List<Customer> {
		new Customer() { Name = "David", Age = 31, Gender = 'M' },
		new Customer() { Name = "Mary", Age = 29, Gender = 'F' },
		new Customer() { Name = "Jack", Age = 2, Gender = 'M' },
		new Customer() { Name = "Marta", Age = 1, Gender = 'F' },
		new Customer() { Name = "Moses", Age = 120, Gender = 'M' },
	}).AsQueryable();

	string whereExpression = "customer.Age > 18 && customer.Gender == 'F'";

	var interpreter = new Interpreter();
	Expression<Func<Customer, bool>> expression = interpreter.ParseAsExpression<Func<Customer, bool>>(whereExpression, "customer");

	Assert.That(customers.Where(expression).Count(), Is.EqualTo(1));
}
```

## Syntax and operators

Dynamic Expresso supports a subset of C# expression syntax.

### Operators

<table>
	<thead>
		<tr>
			<th>Category</th><th>Operators</th>
		</tr>
	</thead>
	<tbody>
		<tr>
			<td>Primary</td><td><code>x.y  f(x)  a[x]  x?.y  a?[x]  new  typeof  default(T)</code></td>
		</tr>
		<tr>
			<td>Unary</td><td><code>+  -  !  ~  (T)x</code></td>
		</tr>
		<tr>
			<td>Multiplicative</td><td><code>*  /  %</code></td>
		</tr>
		<tr>
			<td>Additive</td><td><code>+  -</code></td>
		</tr>
		<tr>
			<td>Shift</td><td><code>&lt;&lt;  &gt;&gt;</code></td>
		</tr>
		<tr>
			<td>Relational and type testing</td><td><code>&lt;  &gt;  &lt;=  &gt;=  is  as</code></td>
		</tr>
		<tr>
			<td>Equality</td><td><code>==  !=</code></td>
		</tr>
		<tr>
			<td>Logical and bitwise AND</td><td><code>&amp;</code></td>
		</tr>
		<tr>
			<td>Logical and bitwise XOR</td><td><code>^</code></td>
		</tr>
		<tr>
			<td>Logical and bitwise OR</td><td><code>|</code></td>
		</tr>
		<tr>
			<td>Conditional AND</td><td><code>&amp;&amp;</code></td>
		</tr>
		<tr>
			<td>Conditional OR</td><td><code>||</code></td>
		</tr>
		<tr>
			<td>Null coalescing</td><td><code>??</code></td>
		</tr>
		<tr>
			<td>Conditional</td><td><code>?:</code></td>
		</tr>
		<tr>
			<td>Assignment</td><td><code>=</code></td>
		</tr>
	</tbody>
</table>

Use parentheses to make the order of evaluation explicit when combining operators.
You can [disable assignment](#security) without disabling equality comparisons.

### Literals

<table>
	<thead>
		<tr>
			<th>Category</th><th>Examples or suffixes</th>
		</tr>
	</thead>
	<tbody>
		<tr>
			<td>Constants</td><td><code>true  false  null</code></td>
		</tr>
		<tr>
			<td>Real literal suffixes</td><td><code>d  f  m</code></td>
		</tr>
		<tr>
			<td>Integer literal suffixes</td><td><code>u l ul lu</code></td>
		</tr>
		<tr>
			<td>String and character literals</td><td><code>"text"  'a'</code></td>
		</tr>
	</tbody>
</table>

Integer literals can also use hexadecimal (`0xFF`) or binary (`0b101`) notation.

String and character literals support the following escape sequences:

- `\'` - single quote, needed for character literals
- `\"` - double quote, needed for string literals
- `\\` - backslash
- `\0` - Unicode character 0
- `\a` - Alert (character 7)
- `\b` - Backspace (character 8)
- `\f` - Form feed (character 12)
- `\n` - New line (character 10)
- `\r` - Carriage return (character 13)
- `\t` - Horizontal tab (character 9)
- `\v` - Vertical tab (character 11)
- `\uXXXX` - Unicode character with the hex code XXXX (for example `\u00E9`)
- `\UXXXXXXXX` - Unicode character with the hex code XXXXXXXX, which can be outside the BMP in string literals (for example `\U0001F600`)
- `\xX` to `\xXXXX` - Unicode character with a hex code of one to four digits (for example `\x41`)

### Accessing members and calling constructors

Expressions can read public fields and properties, invoke methods and call constructors
on available types, subject to the [security restrictions](#security).

```csharp
var target = new Interpreter()
    .SetVariable("x", "hello")
    .SetVariable("this", new DateTime(2015, 1, 24));

Assert.That(target.Eval("x.ToUpperInvariant()"), Is.EqualTo("HELLO"));
Assert.That(target.Eval("x.Length"), Is.EqualTo(5));
Assert.That(target.Eval("Year"), Is.EqualTo(2015));
Assert.That(target.Eval("new DateTime(2015, 1, 24)"), Is.EqualTo(new DateTime(2015, 1, 24)));
```

Dynamic Expresso also supports:

- Indexers, such as `array[0]`
- Generic method calls with inferred type arguments
- Methods with a `params` array
- Array, object and collection initializers, such as `new int[] { 1, 2 }`
- Extension methods on referenced types, including `Enumerable` by default

```csharp
var x = new[] { 10, 30, 4 };
var target = new Interpreter().SetVariable("x", x);
Assert.That(target.Eval("x.Count()"), Is.EqualTo(x.Count()));
```

### Lambda expressions

Parsing lambda syntax (`=>`) is optional and disabled by default.
Enable `InterpreterOptions.LambdaExpressions` to use lambdas in expressions such as this LINQ query:

```csharp
var x = new string[] { "this", "is", "awesome" };
var options = InterpreterOptions.Default | InterpreterOptions.LambdaExpressions; // enable lambda expressions
var target = new Interpreter(options)
	.SetVariable("x", x);

var results = target.Eval<IEnumerable<string>>("x.Where(str => str.Length > 5).Select(str => str.ToUpper())");
Assert.That(results, Is.EqualTo(new[] { "AWESOME" }));
```

You can also evaluate a lambda expression directly as a delegate:

```csharp
var options = InterpreterOptions.Default | InterpreterOptions.LambdaExpressions; // enable lambda expressions
var target = new Interpreter(options)
	.SetVariable("increment", 3); // access a variable from the lambda expression

var myFunc = target.Eval<Func<int, string, string>>("(i, str) => str.ToUpper() + (i + increment)");
Assert.That(myFunc.Invoke(5, "test"), Is.EqualTo("TEST8"));
```

### Case sensitivity

By default, identifiers are case-sensitive: `VARX` and `varx` are different names.
Use `InterpreterOptions.DefaultCaseInsensitive` for case-insensitive lookup:

```csharp
var target = new Interpreter(InterpreterOptions.DefaultCaseInsensitive);

double x = 2;
var parameters = new[] {
	new Parameter("x", x.GetType(), x)
};

Assert.That(target.Eval("x", parameters), Is.EqualTo(x));
Assert.That(target.Eval("X", parameters), Is.EqualTo(x));
```

## Identifier detection

Use `Interpreter.DetectIdentifiers` to find known and unknown identifiers before
parsing an expression. For example, you can prompt the user for missing parameter
values. This step does not validate the expression's syntax.

```csharp
var target = new Interpreter();

var detectedIdentifiers = target.DetectIdentifiers("x + y");

Assert.That(detectedIdentifiers.UnknownIdentifiers,
        Is.EquivalentTo(new[] { "x", "y" }));
```

For a referenced generic type, `DetectIdentifiers` uses the number of type arguments to select the definition.
For example, if both `Tuple<>` and `Tuple<,>` are referenced, `new Tuple<int>(1)` reports `Tuple<>` and `int` as known types.

## Default number type

By default, `45` is an `int` and `4.5` is a `double`. Use `Interpreter.SetDefaultNumberType`
to change how the interpreter treats unsuffixed numbers. For example, use `decimal`
for financial calculations:

```csharp
var target = new Interpreter();

target.SetDefaultNumberType(DefaultNumberType.Decimal);

Assert.That(target.Eval("45"), Is.InstanceOf<System.Decimal>());
Assert.That(target.Eval("10/3"), Is.EqualTo(10M/3M)); // 3.33333333333 instead of 3
```

## Limitations

Dynamic Expresso parses a single expression, not a complete C# program.
It does not support statement blocks, loops (`for`, `foreach`, `while`, `do`)
or explicit type arguments on method calls such as `Method<int>(arg)`.
This last restriction does not apply to referenced generic types such as `List<int>`.

Support for [lambda expressions](#lambda-expressions) and dynamic objects is partial.
For example, you can use expression-bodied lambdas, but not statement-bodied lambdas.

## Exceptions

Syntax errors raise `DynamicExpresso.Exceptions.ParseException`. More specific
exceptions include `UnknownIdentifierException` and `NoApplicableMethodException`.
Errors during evaluation, such as an exception thrown by a method you expose,
are distinct from parsing errors.

## Performance and multithreading

If you evaluate the same expression repeatedly, parse it once and reuse the
resulting [lambda with different parameter values](#parameters).

Configure an `Interpreter` before sharing it across threads. Multiple threads
can call `Parse` and `Eval` concurrently as long as no thread changes the
configuration. Do not call methods such as `SetVariable` or `Reference` during
concurrent use. The thread safety of `Lambda` and `Parameter` does not extend
to mutable objects or methods that you expose to expressions.

## Security

**Dynamic Expresso is not a security sandbox.** Expressions run with the permissions
of the host application. When accepting user input, consider what callers can
access through built-in types, referenced types, variables, parameters and functions,
including objects returned by their members.

Assignment is enabled by default. To disable the `=` operator, use:

```csharp
var target = new Interpreter().EnableAssignment(AssignmentOperators.None);
```

This does not prevent calls to methods that modify state.

By default, the interpreter restricts reflection on `Type` and `MemberInfo`.
For example, it allows `typeof(double).Name` but rejects both of these expressions:

```csharp
var target = new Interpreter();
Assert.Throws<DynamicExpresso.Exceptions.ReflectionNotAllowedException>(
    () => target.Eval("typeof(double).GetMethods()"));
Assert.Throws<DynamicExpresso.Exceptions.ReflectionNotAllowedException>(
    () => target.Eval("typeof(double).Assembly"));
```

If trusted expressions require reflection, you can enable it explicitly:

```csharp
var target = new Interpreter().EnableReflection();
```

## Usage scenarios

- Let users define business rules without recompiling the application.
- Evaluate formulas with values supplied at runtime.
- Build LINQ filters from expressions entered by users.

## Future roadmap

See the [open issues](https://github.com/dynamicexpresso/DynamicExpresso/issues)
and [milestones](https://github.com/dynamicexpresso/DynamicExpresso/milestones).

## Help and support

See the [FAQ](https://github.com/dynamicexpresso/DynamicExpresso/wiki/FAQ)
or visit the [GitHub repository](https://github.com/dynamicexpresso/DynamicExpresso).

## Maintainers

Dynamic Expresso is maintained by [@davideicardi](https://github.com/davideicardi) and [@metoule](https://github.com/metoule).

## Credits

Dynamic Expresso builds on two earlier works:

- “Converting String Expressions to Funcs with FunctionFactory” by Matthew Abbott
- DynamicQuery (Dynamic LINQ), a Visual Studio 2008 sample

Thanks to all [contributors](https://github.com/dynamicexpresso/DynamicExpresso/graphs/contributors)!

## Other resources and related projects

For more complex C# scripts, consider the [Roslyn scripting API](https://github.com/dotnet/roslyn/wiki/Scripting-API-Samples).

Other related projects include:

- C# scripting and expression evaluation: Mono.CSharp, [CSharpEval](https://github.com/DavidWynne/CSharpEval), CSharp Eval, C# Expression Evaluator, CS-Script and [TagBites.Expressions](https://github.com/TagBites/TagBites.Expressions)
- Mathematical expressions: [NCalc](https://github.com/ncalc/ncalc)
- JavaScript: [Jint](https://github.com/sebastienros/jint), [Jurassic](https://github.com/paulbartrum/jurassic), JavaScript.NET and IronJS
- Other scripting tools: IronRuby, IronPython and paxScript.NET

## Continuous integration

[GitHub Actions](https://github.com/dynamicexpresso/DynamicExpresso/actions/workflows/ci.yml) builds and tests changes pushed to
`main` and pull requests targeting `main`.

See [Releases and package publishing](https://github.com/dynamicexpresso/DynamicExpresso/blob/main/CONTRIBUTING.md#releases-and-package-publishing)
for details on snapshot and official releases.

## Contributing

See the [contributor guide](https://github.com/dynamicexpresso/DynamicExpresso/blob/main/CONTRIBUTING.md) for the project structure, design principles,
[build and test commands](https://github.com/dynamicexpresso/DynamicExpresso/blob/main/CONTRIBUTING.md#build-and-test), and pull request guidelines.

## Release notes

See the [releases page](https://github.com/dynamicexpresso/DynamicExpresso/releases).
