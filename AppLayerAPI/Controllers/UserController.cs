using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using BLL.Service;
using BLL.Models;

namespace AppLayerAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UserController : ControllerBase
    {
        UserService service;
        public UserController(UserService service)
        {
            this.service = service;
        }

        [HttpGet("all")]
        public IActionResult GetAllUsers()
        {
            var data = service.GetAllUsers();
            var response = data.Select(user => new UserResponseModel
            {
                UserId = user.UserId,
                UserName = user.UserName,
                Email = user.Email,
                Role = user.Role,
                AccountStatus = user.AccountStatus,
                CreatedAt = user.CreatedAt,
                UpdatedAt = user.UpdatedAt,
                RestrictedUntil = user.RestrictedUntil
            }).ToList();

            return Ok(response);
        }

        [HttpGet("{id}")]
        public IActionResult GetUserById(int id)
        {
            var data = service.GetUserById(id);

            if (data == null)
            {
                return NotFound();
            }

            var response = new UserResponseModel
            {
                UserId = data.UserId,
                UserName = data.UserName,
                Email = data.Email,
                Role = data.Role,
                AccountStatus = data.AccountStatus,
                CreatedAt = data.CreatedAt,
                UpdatedAt = data.UpdatedAt,
                RestrictedUntil = data.RestrictedUntil
            };

            return Ok(response);
        }

        [HttpPost]
        public IActionResult CreateUser(UserModel UserModel)
        {
            var data = service.CreateUser(UserModel);

            if (data)
            {
                return Ok("User Created Successfully!");
            }

            return BadRequest("User Creation Failed!");
        }

        [HttpPut]
        public IActionResult UpdateUser(UserModel UserModel)
        {
            var data = service.UpdateUser(UserModel);

            if (!data)
            {
                return BadRequest("User Update Failed!");
            }

            if (!string.IsNullOrWhiteSpace(UserModel.Password) &&
                !service.UpdatePassword(UserModel.UserId, UserModel.Password))
            {
                return BadRequest("Password Update Failed!");
            }

            return Ok("User Updated Successfully!");
        }

        [HttpDelete("{id}")]
        public IActionResult DeleteUser(int id)
        {
            var data = service.DeleteUser(id);

            if (data)
            {
                return Ok("User deleted Successfully!");
            }

            return BadRequest("User deletion failed!");
        }
    }
}
