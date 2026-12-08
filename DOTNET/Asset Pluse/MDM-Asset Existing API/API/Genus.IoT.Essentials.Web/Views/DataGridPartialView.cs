using System.Collections.Generic;
using System.Data;

namespace Genus.IoT.Essentials.Web.Views
{
    public class DataGridPartialView
    {
        public List<HeadingData> HeadingData { get; set; }
        public GridOption Options { get; set; }
        public List<Actions> Actions { get; set; }
        public DataTable RowData { get; set; }
        public Paging Pagination { get; set; }
        public DataGridPartialView(DataColumnCollection columns)
        {
            Options = new GridOption();
            if (columns != null)
            {
                HeadingData = new List<HeadingData>();
                foreach (DataColumn column in columns)
                {
                    object unit = column.ExtendedProperties["Unit"];
                    object format = column.ExtendedProperties["Format"];
                    object isLink = column.ExtendedProperties["IsLink"];
                    object linkDisplay = column.ExtendedProperties["LinkDisplay"];
                    object needHover = column.ExtendedProperties["NeedHover"];
                    object route = column.ExtendedProperties["Route"];
                    object isPopUp = column.ExtendedProperties["IsPopUp"];
                    object isFileDownload = column.ExtendedProperties["IsFileDownload"];

                    HeadingData.Add(new HeadingData()
                    {
                        Visible = column.ColumnMapping == MappingType.Hidden ? false : true,
                        Name = column.ColumnName,
                        ColumnName = column.Caption,
                        Format = format is not null ? format.ToString() : null,
                        Unit = unit is not null ? unit.ToString() : null,
                        IsLink = isLink is not null ? (bool)isLink : null,
                        LinkDisplay = linkDisplay is not null ? linkDisplay.ToString() : null,
                        NeedHover = needHover is not null ? (bool)needHover : null,
                        Route = route is not null ? route.ToString() : null,
                        IsPopUp = isPopUp is not null && (bool)isPopUp ? true : null,
                        IsFileDownload = isFileDownload is not null && (bool)isFileDownload ? true : null,
                    });
                }
            }
        }

        public static DataGridPartialView Build(DataTable dataTable, Paging paging = null, GridOption options = null, List<Actions> actions = null)
        {
            DataGridPartialView dataGrid = new DataGridPartialView(dataTable.Columns);

            dataGrid.Options = options is not null ? options : new GridOption();
            dataGrid.Actions = actions;
            dataGrid.RowData = dataTable;
            dataGrid.Pagination = paging;

            return dataGrid;
        }
    }

    public static class DataColumnExtensions
    {
        public static void SetUnit(this DataColumn column, string unit)
        {
            column.ExtendedProperties["Unit"] = unit;
        }

        public static void SetFormat(this DataColumn column, string format)
        {
            column.ExtendedProperties["Format"] = format;
        }

        public static void SetLinkDisplay(this DataColumn column, string linkDisplay)
        {
            column.ExtendedProperties["LinkDisplay"] = linkDisplay;
        }

        public static void SetIsLink(this DataColumn column, bool isLink)
        {
            column.ExtendedProperties["IsLink"] = isLink;
        }

        public static void SetNeedHover(this DataColumn column, bool needHover)
        {
            column.ExtendedProperties["NeedHover"] = needHover;
        }

        public static void SetRoute(this DataColumn column, string route, bool isPopUp = false)
        {
            column.ExtendedProperties["Route"] = route;

            if(isPopUp)
            {
                column.ExtendedProperties["IsPopUp"] = isPopUp;
            }
        }

        public static void SetIsFileDownload(this DataColumn column, bool isFileDownload)
        {
            column.ExtendedProperties["IsFileDownload"] = isFileDownload;
        }
    }
}
