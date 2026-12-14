using Bl.Exceptions;
using Dal.Abstractions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;

namespace Web.Errors
{
    // Turns unhandled exceptions into ProblemDetails responses:
    // NotFoundException -> 404, InvalidQueryException -> 400, a database constraint violation or a reference to an inactive item -> 409, anything else -> 500.
    // Logging is not done here: ExceptionHandlerMiddleware already logs every exception it receives.
    public sealed class GlobalExceptionHandler : IExceptionHandler
    {
        private readonly IProblemDetailsService problemDetailsService;
        private readonly IHostEnvironment environment;

        public GlobalExceptionHandler(IProblemDetailsService problemDetailsService, IHostEnvironment environment)
        {
            this.problemDetailsService = problemDetailsService;
            this.environment = environment;
        }

        public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
        {
            ProblemDetails problem = exception switch
            {
                NotFoundException notFound => CreateNotFoundProblem(notFound),
                InvalidQueryException invalidQuery => CreateInvalidQueryProblem(invalidQuery),
                InactiveReferenceException inactive => CreateInactiveReferenceProblem(inactive),
                DbUpdateException dbUpdate when IsConstraintViolation(dbUpdate) => CreateConflictProblem(),
                _ => CreateServerErrorProblem(exception)
            };

            httpContext.Response.StatusCode = problem.Status ?? StatusCodes.Status500InternalServerError;

            return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
            {
                HttpContext = httpContext,
                ProblemDetails = problem,
                Exception = exception
            });
        }

        private static ProblemDetails CreateNotFoundProblem(NotFoundException exception)
        {
            return new ProblemDetails
            {
                Status = StatusCodes.Status404NotFound,
                Title = "Resource not found.",
                Detail = exception.Message
            };
        }

        // SQL Server: 547 foreign key, 2601 unique index, 2627 unique or primary key.
        private static bool IsConstraintViolation(DbUpdateException exception)
        {
            return exception.InnerException is SqlException { Number: 547 or 2601 or 2627 };
        }

        private static ProblemDetails CreateInactiveReferenceProblem(InactiveReferenceException exception)
        {
            return new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "The item is not active.",
                Detail = exception.Message
            };
        }

        private static ProblemDetails CreateConflictProblem()
        {
            return new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "The operation conflicts with related data.",
                Detail = "Another item still refers to this one, a referenced item does not exist, or the value already exists."
            };
        }

        private static ProblemDetails CreateInvalidQueryProblem(InvalidQueryException exception)
        {
            return new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Invalid query.",
                Detail = exception.Message
            };
        }

        private ProblemDetails CreateServerErrorProblem(Exception exception)
        {
            ProblemDetails problem = new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "An unexpected error occurred."
            };
            // Internal details help local debugging but must not leak to clients outside Development.
            if (environment.IsDevelopment())
            {
                problem.Detail = exception.Message;
                problem.Extensions["exception"] = exception.ToString();
            }
            return problem;
        }
    }
}
