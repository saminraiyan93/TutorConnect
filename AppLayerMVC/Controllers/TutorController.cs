using AppLayerMVC.Models;
using BLL.Models;
using BLL.Service;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;


namespace AppLayerMVC.Controllers
{
    [Authorize]
    public class TutorController : Controller
    {
        TutorOfferingService tutorOfferingService;
        CourseService courseService;
        StudentRequestService studentRequestService;
        DepartmentService departmentService;
        public TutorController(TutorOfferingService tutorOfferingService, CourseService courseService, StudentRequestService studentRequestService, DepartmentService departmentService)
        {
            this.tutorOfferingService = tutorOfferingService;
            this.courseService = courseService;
            this.studentRequestService = studentRequestService;
            this.departmentService = departmentService;
        }
        public IActionResult Index(string? search, string? sort, int? departmentId, int? courseId)
        {
            var tutorOffers = tutorOfferingService.SearchTutorOfferingsWithInfo(search, sort, departmentId, courseId);
            var departments = departmentService.GetAllActiveDepartments();
            var courses = courseService.GetAllCourseWithInfo();
            ViewBag.Departments = departments;
            ViewBag.Courses = courses;
            ViewBag.DepartmentId = departmentId;
            ViewBag.CourseId = courseId;
            ViewBag.Search = search?.Trim();
            ViewBag.Sort = sort?.Trim().ToLower();
            return View(tutorOffers);
        }

        public IActionResult TutorOfferViewDetails(int id)
        {
            var tutorOffer = tutorOfferingService.GetTutorOfferingWithInfoById(id);
            return View(tutorOffer);
        }





        [HttpGet]
        public IActionResult PostTutoringRequest()
        {
            if (User.IsInRole("Admin") || User.IsInRole("SuperAdmin"))
            {
                return Forbid();
            }

            var courses = courseService.GetAllCourseWithInfo();
            ViewBag.Courses = courses;
            ViewBag.UserName = HttpContext.Session.GetString("UserName");

            if (Request.Query["message"] == "too-many-tutor-offers")
            {
                ViewBag.PostMessage = "Too many tutor offer attempts. Please try again in 15 minutes.";
            }

            return View(new StudentRequestViewModel());
        }

        [HttpPost]
        [EnableRateLimiting("tutor-offer-post")]
        [ValidateAntiForgeryToken]
        public IActionResult PostTutoringRequest(StudentRequestViewModel StudentRequestViewModel)
        {
            if (User.IsInRole("Admin") || User.IsInRole("SuperAdmin"))
            {
                return Forbid();
            }

            //var userId = HttpContext.Session.GetString("UserId");
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);


            ViewBag.UserName = HttpContext.Session.GetString("UserName");
            if (string.IsNullOrEmpty(userId))
            {
                return RedirectToAction("Login", "Account");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Courses = courseService.GetAllCourseWithInfo();
                return View(StudentRequestViewModel);
            }

            if (StudentRequestViewModel.BudgetType == "Free")
            {
                StudentRequestViewModel.BudgetPerLecture = 0;
            }

            var studentRequest = new StudentRequestModel
            {
                UserId = Convert.ToInt32(userId),
                CourseId = StudentRequestViewModel.CourseId,
                CoverageType = StudentRequestViewModel.CoverageType,
                TopicDescription = StudentRequestViewModel.TopicDescription,
                PostTitle = StudentRequestViewModel.PostTitle,
                TeachingMode = StudentRequestViewModel.TeachingMode,
                BudgetType = StudentRequestViewModel.BudgetType,
                BudgetPerLecture = StudentRequestViewModel.BudgetPerLecture,
                Availability = StudentRequestViewModel.Availability,
                ConnectVia = StudentRequestViewModel.ConnectVia,
                ConnectValue = StudentRequestViewModel.ConnectValue,
                PostStatus = "Active"
            };

            var data = studentRequestService.CreateStudentRequest(studentRequest);

            if (data)
            {
                TempData["SuccessMessage"] = "Your student request was submitted and is pending admin approval. View its status here:";
                TempData["SuccessLinkText"] = "Manage Student Requests";
                TempData["SuccessLinkController"] = "Post";
                TempData["SuccessLinkAction"] = "ManageStudentRequests";
                return RedirectToAction("Index", "Student");
            }

            ModelState.AddModelError("", "Unable to create tutoring request. Please try again.");
            ViewBag.Courses = courseService.GetAllCourseWithInfo();
            return View(StudentRequestViewModel);
        }

    }
}
