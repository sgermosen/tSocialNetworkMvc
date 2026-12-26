namespace Tetas.Web.Config
{
    using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

    public static class SpanishBindingMessages
    {
        public static void Apply(DefaultModelBindingMessageProvider messages)
        {
            messages.SetAttemptedValueIsInvalidAccessor((value, name) => $"«{value}» no es un valor válido.");
            messages.SetNonPropertyAttemptedValueIsInvalidAccessor(value => $"«{value}» no es un valor válido.");
            messages.SetUnknownValueIsInvalidAccessor(name => "Ese valor no es válido.");
            messages.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Ese valor no es válido.");
            messages.SetValueIsInvalidAccessor(value => $"«{value}» no es un valor válido.");
            messages.SetValueMustNotBeNullAccessor(value => "Completa este campo.");
            messages.SetMissingBindRequiredValueAccessor(name => "Completa este campo.");
            messages.SetMissingKeyOrValueAccessor(() => "Completa este campo.");
            messages.SetMissingRequestBodyRequiredValueAccessor(() => "Faltan datos en la solicitud.");
            messages.SetValueMustBeANumberAccessor(name => "Escribe un número.");
            messages.SetNonPropertyValueMustBeANumberAccessor(() => "Escribe un número.");
        }
    }
}
