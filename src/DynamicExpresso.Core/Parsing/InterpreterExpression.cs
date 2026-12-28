using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using DynamicExpresso.Exceptions;
using DynamicExpresso.Reflection;
using DynamicExpresso.Resources;

namespace DynamicExpresso.Parsing
{
	internal class InterpreterExpression : Expression
	{
		private readonly Interpreter _interpreter;
		private readonly string _expressionText;
		private readonly IList<Parameter> _parameters;
		private Type _type;

		// shared with the copies created by WithoutType: a lambda is parsed once per delegate type,
		// because parsing it again for each evaluation is exponential for nested lambdas
		private readonly Dictionary<Type, LambdaExpression> _parsedLambdas = new Dictionary<Type, LambdaExpression>();

		public InterpreterExpression(ParserArguments parserArguments, string expressionText, params ParameterWithPosition[] parameters)
		{
			var settings = parserArguments.Settings.Clone();
			_interpreter = new Interpreter(settings);
			_expressionText = expressionText;
			_parameters = parameters;

			// Take the parent expression's parameters and set them as an identifier that
			// can be accessed by any lower call
			// note: this doesn't impact the initial settings, because they're cloned
			foreach (var dp in parserArguments.DeclaredParameters)
			{
				// Have to mark the parameter as "Used" otherwise we can get a compilation error.
				parserArguments.TryGetParameters(dp.Name, out var pe);
				_interpreter.SetIdentifier(new Identifier(dp.Name, pe));
			}

			foreach (var myParameter in parameters)
			{
				if (settings.Identifiers.ContainsKey(myParameter.Name))
				{
					throw new ParseException(string.Format(ErrorMessages.DuplicateLocalParameterDeclaration, myParameter.Name), myParameter.Position);
				}
			}

			// prior to evaluation, we don't know the generic arguments types
			_type = ReflectionExtensions.GetFuncType(parameters.Length);
		}

		public IList<Parameter> Parameters
		{
			get { return _parameters; }
		}

		public override Type Type
		{
			get { return _type; }
		}

		internal LambdaExpression EvalAs(Type delegateType)
		{
			if (!IsCompatibleWithDelegate(delegateType))
				return null;

			if (!_parsedLambdas.TryGetValue(delegateType, out var lambdaExpr))
			{
				lambdaExpr = _interpreter.ParseAsExpression(delegateType, _expressionText, _parameters.Select(p => p.Name).ToArray());
				_parsedLambdas.Add(delegateType, lambdaExpr);
			}

			_type = lambdaExpr.Type;
			return lambdaExpr;
		}

		/// <summary>
		/// Returns a copy of this lambda that wasn't evaluated yet.
		/// </summary>
		internal InterpreterExpression WithoutType()
		{
			var lambda = (InterpreterExpression)MemberwiseClone();
			lambda._type = ReflectionExtensions.GetFuncType(_parameters.Count);
			return lambda;
		}

		/// <summary>
		/// Returns the delegate type that C# prefers for this lambda, or null if the type of the lambda's body doesn't decide.
		/// </summary>
		internal Type FindBestDelegateType(IList<Type> delegateTypes)
		{
			var signatures = delegateTypes.Select(t => t.GetMethod("Invoke")).ToList();
			var parameterTypes = signatures.Select(s => s.GetParameters().Select(p => p.ParameterType).ToList()).ToList();

			if (parameterTypes.Any(p => !p.SequenceEqual(parameterTypes[0])))
				return null;

			var parameters = _parameters.Zip(parameterTypes[0], (p, type) => new Parameter(p.Name, type)).ToArray();
			var lambda = _interpreter.Parse(_expressionText, parameters);
			var body = lambda.Expression;

			// null, or a dynamic expression
			if (body.Type == typeof(object))
				return null;

			// a body that uses no parameter can be a constant, which has more implicit conversions than its type (e.g. 1 to short)
			var canBeConstant = !lambda.UsedParameters.Any();

			bool IsApplicable(Type returnType) => returnType == body.Type || (!canBeConstant
				&& (returnType == typeof(void) ? body is MethodCallExpression : TypeUtils.IsCompatibleWith(body.Type, returnType)));

			var returnTypes = signatures.Select(s => s.ReturnType).Where(IsApplicable).Distinct().ToList();
			var best = returnTypes.FirstOrDefault(t => returnTypes.All(other => t == other || IsBetterReturnType(body.Type, t, other)));
			return best == null ? null : delegateTypes[signatures.FindIndex(s => s.ReturnType == best)];
		}

		private static bool IsBetterReturnType(Type bodyType, Type type, Type other)
		{
			// any Func is better than an Action
			if (type == typeof(void) || other == typeof(void))
				return other == typeof(void);

			if (type == bodyType || TypeUtils.IsCompatibleWith(type, other))
				return true;

			// a ulong converts to double and decimal, and C# reports an ambiguous call: prefer decimal
			return (bodyType == typeof(ulong) || bodyType == typeof(ulong?))
				&& (type == typeof(decimal) || type == typeof(decimal?)) && !TypeUtils.IsCompatibleWith(other, type);
		}

		internal bool IsCompatibleWithDelegate(Type target)
		{
			if (!target.IsGenericType || target.BaseType != typeof(MulticastDelegate))
				return false;

			var genericTypeDefinition = target.GetGenericTypeDefinition();
			return genericTypeDefinition == ReflectionExtensions.GetFuncType(_parameters.Count)
				|| genericTypeDefinition == ReflectionExtensions.GetActionType(_parameters.Count);
		}
	}
}
