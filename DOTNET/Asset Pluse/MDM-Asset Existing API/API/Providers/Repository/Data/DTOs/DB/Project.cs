using System;

namespace Providers.Repository.Data.DTOs.DB
{
    public class Project
    {
        public int Id { get; set; }
        public string PrjctName { get; set; }
        public string NickName { get; set; }
        public DateTime PlndStartDate { get; set; }
        public DateTime ActlStartDate { get; set; }
        public DateTime PlndEndDate { get; set; }
        public DateTime ActlEndDate { get; set; }
        public string Nature { get; set; }
        public string Rfp { get; set; }
        public int TtlQty { get; set; }
        public DateTime CreatedDate { get; set; }
        public int CreatedBy { get; set; }
        public bool IsActive { get; set; }
    }
}
