using Dirt.Lexer;
using Dirt.Parser.Nodes;

namespace Dirt.TypeChecker
{
    public class TypeChecker
    {
        private Dictionary<string, DirtType> _environment = new Dictionary<string, DirtType>();

        private Dictionary<string, FunctionDeclaration> _functions = new Dictionary<string, FunctionDeclaration>();

        public void Check(List<AstNode> nodes)
        {
            foreach (AstNode node in nodes)
                if (node is FunctionDeclaration f)
                    _functions[f.Name] = f;

            foreach (AstNode node in nodes)
                CheckStatement(node);
        }

        private void CheckStatement(AstNode node)
        {
            switch (node)
            {
                case OutStatement o:
                    InferType(o.Value);
                    break;
                case VarDeclaration v:
                    DirtType declared = TokenToDirtType(v.Type);
                    DirtType valueType = InferType(v.Value);
                    if(declared != valueType)
                    {
                        throw new Exception($"Type missmatch {declared} {valueType}");
                    }
                    _environment[v.Name] = declared;
                    break;
                case WhenStatementNode w:
                    if(InferType(w.Condition) != DirtType.Bool)
                    {
                        throw new Exception($"Unexpected Condition type {InferType(w.Condition)}");
                    }
                    foreach(AstNode a in w.Body)
                    {
                        CheckStatement(a);
                    }
                    if(w.Otherwise != null)
                    {
                        foreach(AstNode a in w.Otherwise)
                        {
                            CheckStatement(a);
                        }
                    }
                    break;
                case Assignment a:
                    if (!_environment.ContainsKey(a.Name))
                    {
                        throw new Exception($"Assignment failed {a.Name}");
                    }
                    DirtType exists = _environment[a.Name];
                    DirtType newType = InferType(a.Value);
                    if(exists != newType)
                    {
                        throw new Exception($"Type missmatch {exists} {newType}");
                    }
                    break;
                case RepeatStatementNode r:
                    if(r.Count != null)
                    {
                       if(InferType(r.Count)!= DirtType.Int)
                        {
                            throw new Exception($"Unexpected Type {InferType(r.Count)}");
                        }
                    }
                    foreach (AstNode a in r.Body)
                    {
                        CheckStatement(a);
                    }
                    break;
                case StopStatementNode s:
                    if (s.Value != null)
                        InferType(s.Value);
                    break;
                case MatchStatementNode m:
                    InferType(m.Value);
                    foreach (MatchArm arm in m.Arms)
                    {
                        foreach (AstNode a in arm.Body)
                        {
                            CheckStatement(a);
                        }
                    }
                    break;
                case FunctionDeclaration f:
                    _functions[f.Name] = f;
                    Dictionary<string, DirtType> oldEnv = _environment;
                    _environment = new Dictionary<string, DirtType>();
                    foreach (Parameter p in f.Parameters)
                        _environment[p.Name] = TokenToDirtType(p.Type);
                    foreach (AstNode stmt in f.Body)
                        CheckStatement(stmt);
                    _environment = oldEnv;
                    break;
                default:
                    throw new Exception($"Cannot execute node {node.GetType().Name}");
            }
        }

        private DirtType InferType(AstNode node)
        {
            switch (node)
            {

                case UnaryExpression u:
                    DirtType operandType = InferType(u.Operand);
                    if(u.Op == TokenType.Not)
                    {
                        if (operandType != DirtType.Bool)
                        {
                            throw new Exception($"Unexpected Type {operandType}");
                        }
                        return DirtType.Bool;
                    }
                    throw new Exception($"Unknown unary operator {u.Op}");
                case BinaryExpression b:

                    DirtType left = InferType(b.Left);
                    DirtType right = InferType(b.Right);

                    if(b.Op == TokenType.And || b.Op == TokenType.Or)
                    {
                        if (left == DirtType.Bool && right == DirtType.Bool)
                        {
                            return DirtType.Bool;
                        }
                        throw new Exception($"Unexpected Operator {b.Op}");
                    }
                    if (left == DirtType.String && right == DirtType.String)
                    {
                        if (b.Op == TokenType.Plus)
                            return DirtType.String;
                        throw new Exception("Only + is allowed for strings");
                    }

                    if (b.Op == TokenType.Smaller || b.Op == TokenType.Greater || b.Op == TokenType.SmallerEquals || b.Op == TokenType.GreaterEquals || b.Op == TokenType.EqualsEquals || b.Op == TokenType.NotEquals)
                    {
                        return DirtType.Bool;
                    }
                    if ((left == DirtType.Int || left == DirtType.Dec) && (right == DirtType.Int || right == DirtType.Dec))
                    {
                        if (left == DirtType.Dec || right == DirtType.Dec)
                            return DirtType.Dec;
                        return DirtType.Int;
                    }
                    if (left != right)
                        throw new Exception($"Type missmatch {left} {right}");
                    return left;
                case FunctionCall f:
                    if (!_functions.ContainsKey(f.Name))
                        throw new Exception($"Undefined function '{f.Name}'");
                    FunctionDeclaration func = _functions[f.Name];
                    if (f.Args.Count != func.Parameters.Count)
                        throw new Exception($"Function '{f.Name}' expects {func.Parameters.Count} arguments, got {f.Args.Count}");
                    for (int i = 0; i < f.Args.Count; i++)
                    {
                        DirtType argType = InferType(f.Args[i]);
                        DirtType paramType = TokenToDirtType(func.Parameters[i].Type);
                        if (argType != paramType)
                            throw new Exception($"Argument {i + 1} of '{f.Name}': expected {paramType}, got {argType}");
                    }
                    if (func.ReturnType == null)
                        throw new Exception($"Function '{f.Name}' has no return value");
                    return TokenToDirtType(func.ReturnType.Value);
                case NumberLiteralNode n:
                    return DirtType.Int;
                case DecimalLiteralNode d:
                    return DirtType.Dec;
                case StringLiteralNode s:
                    return DirtType.String;
                case BoolLiteralNode bo:
                    return DirtType.Bool;
                case IdentifierNode i:
                    if (!_environment.ContainsKey(i.Name))
                    {
                        throw new Exception($"Undefined variable '{i.Name}'");
                    }
                    return _environment[i.Name];
                default:
                    throw new Exception($"Cannot evaluate node {node.GetType().Name}");
            }
        }

        private DirtType TokenToDirtType(TokenType t)
        {
            switch (t)
            {
                case TokenType.IntegerType: return DirtType.Int;
                case TokenType.StringType: return DirtType.String;
                case TokenType.DecimalType: return DirtType.Dec;
                case TokenType.BoolType: return DirtType.Bool;
                default: throw new Exception($"Undefined Type '{t}'");
            }
        }
    }
}

