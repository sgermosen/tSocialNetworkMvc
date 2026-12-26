namespace Tetas.Web.Services
{
    public enum ResultStatus
    {
        Ok,
        NotFound,
        Forbidden,
        Invalid
    }

    public class Result
    {
        public ResultStatus Status { get; protected set; }

        public string Message { get; protected set; }

        public bool Succeeded => Status == ResultStatus.Ok;

        public static Result Ok()
        {
            return new Result();
        }

        public static Result NotFound()
        {
            return new Result { Status = ResultStatus.NotFound, Message = "Eso ya no existe o no tienes acceso." };
        }

        public static Result Forbidden(string message = "No tienes permiso para hacer eso.")
        {
            return new Result { Status = ResultStatus.Forbidden, Message = message };
        }

        public static Result Invalid(string message)
        {
            return new Result { Status = ResultStatus.Invalid, Message = message };
        }
    }

    public class Result<T> : Result
    {
        public T Value { get; private set; }

        public static implicit operator Result<T>(T value)
        {
            return new Result<T> { Value = value };
        }

        public static Result<T> From(Result result)
        {
            return new Result<T> { Status = result.Status, Message = result.Message };
        }

        public new static Result<T> NotFound()
        {
            return From(Result.NotFound());
        }

        public new static Result<T> Forbidden(string message = "No tienes permiso para hacer eso.")
        {
            return From(Result.Forbidden(message));
        }

        public new static Result<T> Invalid(string message)
        {
            return From(Result.Invalid(message));
        }
    }
}
