namespace Tetas.Infraestructure.Data
{
    using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
    using System;

    public class UtcDateTimeConverter : ValueConverter<DateTime, DateTime>
    {
        public UtcDateTimeConverter() : base(
            value => value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : value,
            value => DateTime.SpecifyKind(value, DateTimeKind.Utc))
        {
        }
    }
}
