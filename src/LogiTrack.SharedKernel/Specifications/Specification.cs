namespace LogiTrack.SharedKernel.Specifications;

using System.Linq.Expressions;

public abstract class Specification<T>
{
    public Expression<Func<T, bool>>? Criteria { get; protected set; }
    public List<Expression<Func<T, object>>> Includes { get; } = [];
    public List<string> IncludeStrings { get; } = [];
    public Expression<Func<T, object>>? OrderBy { get; protected set; }
    public Expression<Func<T, object>>? OrderByDescending { get; protected set; }
    public int Take { get; protected set; }
    public int Skip { get; protected set; }
    public bool IsPagingEnabled { get; protected set; }
    public bool AsNoTracking { get; protected set; } = true;

    protected void AddInclude(Expression<Func<T, object>> include) => Includes.Add(include);
    protected void AddInclude(string includeString) => IncludeStrings.Add(includeString);
    protected void ApplyPaging(int skip, int take) { Skip = skip; Take = take; IsPagingEnabled = true; }
    protected void ApplyOrderBy(Expression<Func<T, object>> orderBy) => OrderBy = orderBy;
    protected void ApplyOrderByDescending(Expression<Func<T, object>> orderBy) => OrderByDescending = orderBy;

    public Specification<T> And(Specification<T> other) => new CompositeSpecification<T>(this, other, CompositeType.And);
    public Specification<T> Or(Specification<T> other) => new CompositeSpecification<T>(this, other, CompositeType.Or);
}

public enum CompositeType { And, Or }

internal sealed class CompositeSpecification<T> : Specification<T>
{
    public CompositeSpecification(Specification<T> left, Specification<T> right, CompositeType type)
    {
        if (left.Criteria is null && right.Criteria is null) return;
        if (left.Criteria is null) { Criteria = right.Criteria; return; }
        if (right.Criteria is null) { Criteria = left.Criteria; return; }

        var param = System.Linq.Expressions.Expression.Parameter(typeof(T), "x");
        var leftBody = System.Linq.Expressions.Expression.Invoke(left.Criteria, param);
        var rightBody = System.Linq.Expressions.Expression.Invoke(right.Criteria, param);
        var body = type == CompositeType.And
            ? System.Linq.Expressions.Expression.AndAlso(leftBody, rightBody)
            : System.Linq.Expressions.Expression.OrElse(leftBody, rightBody);
        Criteria = System.Linq.Expressions.Expression.Lambda<Func<T, bool>>(body, param);
    }
}
