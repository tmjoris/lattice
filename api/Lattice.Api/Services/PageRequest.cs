namespace Lattice.Api.Services;

public readonly record struct PageRequest(int Page, int PageSize)
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    public int Skip => (Page - 1) * PageSize;

    /// <summary>Validates paging input. Returns errors keyed by parameter name, ready for a 400 response.</summary>
    public static (PageRequest Request, Dictionary<string, string[]> Errors) Create(int? page, int? pageSize)
    {
        var errors = new Dictionary<string, string[]>();
        var p = page ?? 1;
        var size = pageSize ?? DefaultPageSize;

        if (p < 1)
            errors["page"] = ["page must be 1 or more."];
        if (size < 1 || size > MaxPageSize)
            errors["pageSize"] = [$"pageSize must be between 1 and {MaxPageSize}."];

        return (new PageRequest(p, size), errors);
    }
}
