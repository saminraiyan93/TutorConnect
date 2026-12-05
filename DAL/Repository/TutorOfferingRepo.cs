using DAL.EF;
using DAL.EF.Tables;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DAL.Repository
{
    public class TutorOfferingRepo
    {
        TutorConnectContext db;
        public TutorOfferingRepo(TutorConnectContext db)
        {
            this.db = db;
        }

        public List<TutorOffering> GetTutorOfferingsByUserIdWithInfo(int userId)
        {
            return db.TutorOfferings
                .Include(t => t.User)
                .Include(t => t.Course)
                    .ThenInclude(c => c.Department)
                .Where(t => t.UserId == userId &&
                            t.Course.IsActive == "Active" &&
                            t.Course.Department.IsActive == "Active")
                .OrderByDescending(t => t.CreatedAt)
                .ToList();
        }

        public int ConsumeApprovalNotices(int userId)
        {
            var offers = db.TutorOfferings
                .Where(offer => offer.UserId == userId && offer.ApprovalNoticePending)
                .ToList();

            foreach (var offer in offers)
            {
                offer.ApprovalNoticePending = false;
            }

            db.SaveChanges();
            return offers.Count;
        }

        public List<TutorOffering> GetAllTutorOfferingsWithInfo()
        {
            return GetAllTutorOfferingsWithInfo("newest");
        }

        public List<TutorOffering> GetAllTutorOfferingsWithInfo(string sort, int? departmentId = null, int? courseId = null)
        {
            var data = db.TutorOfferings
                .Include(t_o => t_o.User)
                .Include(t_o => t_o.Course)
                    .ThenInclude(c => c.Department)
                .Where(t_o => t_o.PostStatus == "Active" &&
                              t_o.Course.IsActive == "Active" &&
                              t_o.Course.Department.IsActive == "Active" &&
                              (!departmentId.HasValue || t_o.Course.DepartmentId == departmentId.Value) &&
                              (!courseId.HasValue || t_o.CourseId == courseId.Value));

            if (sort == "price-low")
            {
                data = data.OrderBy(t_o => t_o.RateAmount);
            }
            else if (sort == "price-high")
            {
                data = data.OrderByDescending(t_o => t_o.RateAmount);
            }
            else
            {
                data = data.OrderByDescending(t_o => t_o.CreatedAt);
            }

            return data.ToList();
        }

        public List<TutorOffering> SearchTutorOfferingsWithInfo(string search)
        {
            return SearchTutorOfferingsWithInfo(search, "newest");
        }

        public List<TutorOffering> SearchTutorOfferingsWithInfo(string search, string sort, int? departmentId = null, int? courseId = null)
        {
            var data = db.TutorOfferings
                .Include(t_o => t_o.User)
                .Include(t_o => t_o.Course)
                    .ThenInclude(c => c.Department)
                .Where(t_o => t_o.PostStatus == "Active" &&
                              t_o.Course.IsActive == "Active" &&
                              t_o.Course.Department.IsActive == "Active" &&
                              (!departmentId.HasValue || t_o.Course.DepartmentId == departmentId.Value) &&
                              (!courseId.HasValue || t_o.CourseId == courseId.Value) &&
                              (t_o.Course.CourseName.Contains(search) ||
                               t_o.Course.Department.DepartmentName.Contains(search) ||
                               t_o.User.UserName.Contains(search) ||
                               t_o.PostTitle.Contains(search) ||
                               (t_o.TopicDescription != null && t_o.TopicDescription.Contains(search)) ||
                               t_o.CoverageType.Contains(search) ||
                               t_o.TeachingMode.Contains(search) ||
                               t_o.PricingType.Contains(search) ||
                               t_o.Availability.Contains(search)));

            if (sort == "price-low")
            {
                data = data.OrderBy(t_o => t_o.RateAmount);
            }
            else if (sort == "price-high")
            {
                data = data.OrderByDescending(t_o => t_o.RateAmount);
            }
            else
            {
                data = data.OrderByDescending(t_o => t_o.CreatedAt);
            }

            return data.ToList();
        }

        public TutorOffering GetTutorOfferingWithInfoById(int id)
        {
            var data = db.TutorOfferings
                .Include(t => t.User)
                .Include(t => t.Course)
                    .ThenInclude(c => c.Department)
                .FirstOrDefault(t => t.TutorOfferingId == id &&
                                     t.PostStatus == "Active" &&
                                     t.Course.IsActive == "Active" &&
                                     t.Course.Department.IsActive == "Active");

            return data;
        }

        public List<TutorOffering> GetAllTutorOfferings()
        {
            return db.TutorOfferings.ToList();
        }

        public TutorOffering GetTutorOfferingById(int id)
        {
            var data = db.TutorOfferings.Find(id);
            return data;
        }

        public bool CreateTutorOffering(TutorOffering TutorOffering)
        {
            TutorOffering.CreatedAt = DateTime.Now;
            TutorOffering.PostStatus = "Pending";
            TutorOffering.ApprovalNoticePending = false;

            var data = db.TutorOfferings.Add(TutorOffering);
            return db.SaveChanges() > 0;
        }

        public bool UpdateTutorOffering(TutorOffering tutorOffering, int userId)
        {
            var existingOffer = db.TutorOfferings.FirstOrDefault(t =>
                t.TutorOfferingId == tutorOffering.TutorOfferingId &&
                t.UserId == userId);

            if (existingOffer == null)
            {
                return false;
            }

            existingOffer.CourseId = tutorOffering.CourseId;
            existingOffer.CoverageType = tutorOffering.CoverageType;
            existingOffer.TopicDescription = tutorOffering.TopicDescription;
            existingOffer.PostTitle = tutorOffering.PostTitle;
            existingOffer.TeachingMode = tutorOffering.TeachingMode;
            existingOffer.PricingType = tutorOffering.PricingType;
            existingOffer.RateAmount = tutorOffering.RateAmount;
            existingOffer.Availability = tutorOffering.Availability;
            existingOffer.ContactVia = tutorOffering.ContactVia;
            existingOffer.ContactValue = tutorOffering.ContactValue;
            existingOffer.UpdatedAt = DateTime.Now;

            return db.SaveChanges() > 0;
        }

        public bool DeleteTutorOffering(int id, int userId)
        {
            var data = db.TutorOfferings
                .FirstOrDefault(t => t.TutorOfferingId == id && t.UserId == userId);
            if(data == null)
            {
                return false;
            }
            db.TutorOfferings.Remove(data);
            return db.SaveChanges() > 0;
        }
    }
}
