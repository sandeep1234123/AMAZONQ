namespace Genus.IoT.Essentials.Web.Views
{
    public class GridOption
    {
        public bool IsShowSrNo { get; set; } = true;
        public bool IsEnableTranslation { get; set; } = true;
        public int NoOfColumnToFreeze { get; set; } = 0;
        public bool ShowPaginationRow { get; set; } = true;
        public bool ServerPagination { get; set; } = true;
    }
}
