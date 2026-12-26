namespace Tetas.Domain.Helpers
{
    using System.Collections.Generic;

    public static class ClassColors
    {
        public const string Default = "azul";

        public const string Pattern = "rojo|naranja|amarillo|verde|turquesa|azul|morado|rosado";

        public static readonly IReadOnlyList<string> All = Pattern.Split('|');
    }
}
