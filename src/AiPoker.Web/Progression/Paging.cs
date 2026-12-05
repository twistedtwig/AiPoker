namespace AiPoker.Web.Progression;

public static class Paging
{
    public static int CountPages(int totalCount, int pageSize)
    {
        if (pageSize <= 0 || totalCount <= 0)
        {
            return 1;
        }

        return (totalCount + pageSize - 1) / pageSize;
    }
}
