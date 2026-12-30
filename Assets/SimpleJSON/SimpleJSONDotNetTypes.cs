// number conversions the game's copy of SimpleJSON has on top of SimpleJSON.cs (restored from the game)
namespace SimpleJSON
{
    public abstract partial class JSONNode
    {
        public virtual decimal AsDecimal
        {
            get { decimal result; return decimal.TryParse(Value, out result) ? result : 0m; }
            set { Value = value.ToString(); }
        }
        public virtual char AsChar
        {
            get
            {
                if (IsString && Value.Length > 0) return Value[0];
                return IsNumber ? (char)AsInt : '\0';
            }
            set
            {
                if (IsString) Value = value.ToString();
                else if (IsNumber) AsInt = value;
            }
        }
        public virtual uint AsUInt { get { return (uint)AsDouble; } set { AsDouble = value; } }
        public virtual byte AsByte { get { return (byte)AsInt; } set { AsInt = value; } }
        public virtual sbyte AsSByte { get { return (sbyte)AsInt; } set { AsInt = value; } }
        public virtual short AsShort { get { return (short)AsInt; } set { AsInt = value; } }
        public virtual ushort AsUShort { get { return (ushort)AsInt; } set { AsInt = value; } }
    }
}
