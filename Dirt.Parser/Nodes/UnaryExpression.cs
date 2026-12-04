using Dirt.Lexer;

namespace Dirt.Parser.Nodes
{
    public class UnaryExpression : AstNode
    {
        public TokenType Op { get; set; }

        public AstNode Operand { get; set; }

        public UnaryExpression(TokenType op, AstNode operand)
        {
            Op = op;
            Operand = operand;
        }
    }
}
