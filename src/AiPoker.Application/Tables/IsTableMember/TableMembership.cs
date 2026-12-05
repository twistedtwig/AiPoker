namespace AiPoker.Application.Tables.IsTableMember;

public sealed class TableMembership(bool isMember)
{
    public bool IsMember { get; } = isMember;
}
