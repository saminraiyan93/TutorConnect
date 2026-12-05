using AppLayerMVC.Models;
using BLL.Models;
using BLL.Service;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;



namespace AppLayerMVC.Controllers
{
    [Authorize]
    public class StudentController : Controller
    {
        StudentRequestService studentRequestService;
        CourseService courseService;
        TutorOfferingService tutorOfferingService;
        DepartmentService departmentService;

        public StudentController(StudentRequestService studentRequestService, CourseService courseService, TutorOfferingService tutorOfferingService, DepartmentService departmentService)
        {
            this.studentRequestService = studentRequestService;
            this.courseService = courseService;
            this.tutorOfferingService = tutorOfferingService;
            this.departmentService = departmentService;
        }
        public IActionResult Index(string? search, string? sort, int? departmentId, int? courseId)
        {
            var studentRequests = studentRequestService.SearchStudentRequestsWithInfo(search, sort, departmentId, courseId);
            var departments = departmentService.GetAllActiveDepartments();
            var courses = courseService.GetAllCourseWithInfo();
            ViewBag.Departments = departments;
            ViewBag.Courses = courses;
            ViewBag.DepartmentId = departmentId;
            ViewBag.CourseId = courseId;
            ViewBag.Search = search?.Trim();
            ViewBag.Sort = sort?.Trim().ToLower();
            return View(studentRequests);
        }

        public IActionResult StudentRequestViewDetails(int id)
        {
            var studentRequest = studentRequestService.GetStudentRequestWithInfoById(id);
            return View(studentRequest);
        }


        [HttpGet]
        public IActionResult PostStudentRequest()   // User (Teacher) Requests Students [Basically Tutions]
        {
            if (User.IsInRole("Admin") || User.IsInRole("SuperAdmin"))
            {
                return Forbid();
            }

            var courses = courseService.GetAllCourseWithInfo();
            ViewBag.Courses = courses;
            ViewBag.UserName = HttpContext.Session.GetString("UserName");

            if (Request.Query["message"] == "too-many-student-requests")
            {
                ViewBag.PostMessage = "Too many student request attempts. Please try again in 15 minutes.";
            }

            return View(new TutorOfferingViewModel());
        }

        [HttpPost]
        [EnableRateLimiting("student-request-post")]
        [ValidateAntiForgeryToken]
        public IActionResult PostStudentRequest(TutorOfferingViewModel TutorOfferingViewModel)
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
                return View(TutorOfferingViewModel);
            }

            if (TutorOfferingViewModel.PricingType == "Free")
            {
                TutorOfferingViewModel.RateAmount = 0;
            }

            var tutorOffering = new TutorOfferingModel
            {
                UserId = Convert.ToInt32(userId),
                CourseId = TutorOfferingViewModel.CourseId,
                CoverageType = TutorOfferingViewModel.CoverageType,
                TopicDescription = TutorOfferingViewModel.TopicDescription,
                PostTitle = TutorOfferingViewModel.PostTitle,
                TeachingMode = TutorOfferingViewModel.TeachingMode,
                PricingType = TutorOfferingViewModel.PricingType,
                RateAmount = TutorOfferingViewModel.RateAmount,
                Availability = TutorOfferingViewModel.Availability,
                ContactVia = TutorOfferingViewModel.ContactVia,
                ContactValue = TutorOfferingViewModel.ContactValue,
                PostStatus = "Active"

            };

            var data = tutorOfferingService.CreateTutorOffering(tutorOffering);

            if (data)
            {
                TempData["SuccessMessage"] = "Your tutor offer was submitted and is pending admin approval. View its status here:";
                TempData["SuccessLinkText"] = "Manage Tutor Offers";
                TempData["SuccessLinkController"] = "Post";
                TempData["SuccessLinkAction"] = "ManageTutorOffers";
                return RedirectToAction("Index", "Tutor");
            }


            ModelState.AddModelError("", "Unable to create tutor offering. Please try again.");
            ViewBag.Courses = courseService.GetAllCourseWithInfo();
            return View(TutorOfferingViewModel);
        }
    }
}
