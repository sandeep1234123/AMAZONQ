using Genus.IoT.DataPersistence;
using Genus.IoT.Essentials.DataStructures;
using Genus.IoT.Essentials.Extensions;
using Genus.IoT.Essentials.Services;
using System;
using System.Collections.Generic;
using System.Data;
using WS_NotificationService.Data;
using WS_NotificationService.Interfaces;

namespace WS_NotificationService.Repository
{
    public class NotificationRepository : BaseRepository, INotificationRepository
    {
        public NotificationRepository(NotificationStoreContext notificationStoreContext) : base(notificationStoreContext)
        {

        }

        public DataTable Get(RangeRequest rangeRequest, bool isCountRequired, int tenantID, int userID, bool isDebuggingEnabled = false)
        {
            string query = string.Empty;
            ParameterCollection parameters = new ParameterCollection();

            string selectQueryForList = @"SELECT Category, CategoryEvent, Attributes, CreatedDate ";

            string selectQueryForCount = "SELECT Count(1) ";

            if (isCountRequired)
            {
                query = selectQueryForCount;
            }
            else
            {
                query = selectQueryForList;
            }

            query += @" FROM Notifications";

            string whereClause = null;

            if (rangeRequest.Filters?.Count > 0)
            {
                if (rangeRequest.Filters.ContainsKey("createdDateFrom"))
                {
                    DateTime createdDateFrom = Convert.ToDateTime(rangeRequest.Filters["createdDateFrom"]);
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }
                    whereClause += @$" CreatedDate >= @StartDate";
                    parameters.Add("@StartDate", createdDateFrom);
                }

                if (rangeRequest.Filters.ContainsKey("createdDateTo"))
                {
                    DateTime createdDateTo = Convert.ToDateTime(rangeRequest.Filters["createdDateTo"]);
                    if (!string.IsNullOrWhiteSpace(whereClause))
                    {
                        whereClause += " AND";
                    }
                    whereClause += @$" CreatedDate <= @EndDate";
                    parameters.Add("@EndDate", createdDateTo);
                }
            }

            if (rangeRequest.Search?.Count > 0 && rangeRequest.Search.ContainsKey("category"))
            {
                if (!string.IsNullOrWhiteSpace(whereClause))
                {
                    whereClause += " AND";
                }
                string category = rangeRequest.Search["category"].ToString();
                whereClause += $" Category {DataLibraryHelper.CaseInsensitiveLike()} @Category";
                parameters.Add("@Category", $"%{category}%");
            }

            if (!string.IsNullOrWhiteSpace(whereClause))
            {
                query += $" WHERE {whereClause}";
            }

            if (!isCountRequired)
            {
                //query = PaginationQuery(query, "CreatedDate", "desc", rangeRequest, parameters);
            }

            DataTable dataTable = null;

            using (DataLibraryHelper dataLibrary = GetDataLibraryInstance())
            {
                dataTable = dataLibrary.SQLGetDataTable(query, parameters);
            }

            if (dataTable?.Rows.Count > 0 && !isCountRequired)
            {
                dataTable.TableName = "Notifications";
                dataTable.Columns["Category"].ColumnName = "Category";
                dataTable.Columns["CategoryEvent"].ColumnName = "CategoryEvent";
                dataTable.Columns["Attributes"].ColumnName = "Attributes";
                dataTable.Columns["CreatedDate"].ColumnName = "CreatedDate";
            }

            return dataTable;
        }

        public int CreateNotifications(Notification request)
        {
            int identity = -1;
            string sqlQuery = @"INSERT INTO Notifications(Category, CategoryEvent, Title, Attributes, CreatedDate)
	                            VALUES(@Category, @Title, @Title, @Attributes, @CreatedDate)";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@Category", request.Category);
            parameters.Add("@Title", request.Title);
            parameters.Add("@SubTitle", request.SubTitle);
            parameters.Add("@Attributes", request.Parameters);
            parameters.Add<DateTime>("@CreatedDate", DateTime.Now);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                identity = Convert.ToInt32(dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, true));
            }

            return identity;
        }

        public void ModifyUserSubscriptions(int userId, List<UserSubscriptions> request)
        {
            string sqlQuery = @"INSERT INTO UserSubscriptions(UserId, Category, CategoryEvent, IsAppSubsc, AppNotifSendTillDate, 
                                IsEmailSubsc, EmailNotifSendTillDate, IsTextSubsc, TextNotifSendTillDate, CreatedDate)
                                VALUES (@UserId, @Category, @CategoryEvent, @IsAppSubsc, @AppNotifSendTillDate, @IsEmailSubsc, 
                                @EmailNotifSendTillDate, @IsTextSubsc, @TextNotifSendTillDate, @CreatedDate)";

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                dataLibrary.SQLExecuteNonQuery($"DELETE FROM UserSubscriptions WHERE UserId = {userId}", null);

                foreach (var req in request)
                {
                    ParameterCollection parameters = new ParameterCollection();
                    parameters.Add("@UserId", userId);
                    parameters.Add("@Category", req.Category);
                    parameters.Add("@CategoryEvent", req.CategoryEvent);
                    parameters.Add("@IsAppSubsc", req.IsAppSubsc);
                    parameters.Add("@AppNotifSendTillDate", req.AppNotifSendTillDate);
                    parameters.Add("@IsEmailSubsc", req.IsEmailSubsc);
                    parameters.Add("@EmailNotifSendTillDate", req.EmailNotifSendTillDate);
                    parameters.Add("@IsTextSubsc", req.IsTextSubsc);
                    parameters.Add("@TextNotifSendTillDate", req.TextNotifSendTillDate);
                    parameters.Add<DateTime>("@CreatedDate", DateTime.Now);

                    dataLibrary.SQLExecuteNonQuery(sqlQuery, parameters, false);
                }
            }
        }

        public DataTable GetUserSubscriptions(int userId)
        {
            DataTable dataTable = null;

            string sqlQuery = @"SELECT Category, CategoryEvent, IsAppSubsc, AppNotifSendTillDate, IsEmailSubsc, EmailNotifSendTillDate, 
                                IsTextSubsc, TextNotifSendTillDate, CreatedDate FROM UserSubscriptions WHERE  UserId = @UserId";

            ParameterCollection parameters = new ParameterCollection();
            parameters.Add("@UserId", userId);

            using (DataLibraryHelper dataLibrary = base.GetDataLibraryInstance())
            {
                dataTable = dataLibrary.SQLGetDataTable(sqlQuery, parameters);
            }

            return dataTable;
        }
    }
}