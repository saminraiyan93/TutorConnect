using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DAL.Repository;
using BLL.Models;
using AutoMapper;
using DAL.EF.Tables;


namespace BLL.Service
{
    public class UserService
    {
        UserRepo repo;
        IMapper mapper;
        PasswordService passwordService;

        public UserService(UserRepo repo, IMapper mapper, PasswordService passwordService)
        {
            this.repo = repo;
            this.mapper = mapper;
            this.passwordService = passwordService;
        }

        public List<UserModel> GetAllUsers()
        {
            var data = repo.GetAllUsers();
            var mappedObj = mapper.Map<List<UserModel>>(data);
            return mappedObj;
        }

        public UserModel GetUserById(int id)
        {
            var data = repo.GetUserById(id);
            var mappedObj = mapper.Map<UserModel>(data);
            return mappedObj;
        }

        public bool EmailExists(string email, int userId)
        {
            return repo.EmailExists(email, userId);
        }

        public bool IsAccountActive(int id)
        {
            return repo.IsAccountActive(id);
        }

        public bool CreateUser(UserModel obj)
        {
            obj.AccountStatus = "Active";
            obj.Role = "User";

            var mappedObj = mapper.Map<User>(obj);
            mappedObj.Password = passwordService.HashPassword(mappedObj, obj.Password);
            var data = repo.CreateUser(mappedObj);
            return data;
        }

        public bool UpdateUser(UserModel obj)
        {

            var mappedObj = mapper.Map<User>(obj);
            var data = repo.UpdateUser(mappedObj);
            return data;
        }

        public bool UpdatePassword(int userId, string password)
        {
            var user = repo.GetUserById(userId);

            if (user == null)
            {
                return false;
            }

            var passwordHash = passwordService.HashPassword(user, password);
            return repo.UpdatePassword(userId, passwordHash, DateTime.UtcNow);
        }

        public bool DeleteUser(int id)
        {
            var data = repo.DeleteUser(id);
            return data;
        }

    }
}
