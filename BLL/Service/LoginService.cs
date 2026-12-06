using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DAL.Repository;
using BLL.Models;
using AutoMapper;
using DAL.EF.Tables;
using Microsoft.AspNetCore.Identity;


namespace BLL.Service
{
    public class LoginService
    {
        UserRepo repo;
        IMapper mapper;
        PasswordService passwordService;

        public LoginService(UserRepo repo, IMapper mapper, PasswordService passwordService)
        {
            this.repo = repo;
            this.mapper = mapper;
            this.passwordService = passwordService;
        }

        public UserModel? GetUserByEmailAndPassword(string email, string password)
        {
            var data = repo.GetUserByEmail(email);

            if (data == null)
            {
                return null;
            }

            var verificationResult = passwordService.VerifyPassword(data, data.Password, password);

            if (verificationResult == PasswordVerificationResult.Failed)
            {
                return null;
            }

            if (verificationResult == PasswordVerificationResult.SuccessRehashNeeded)
            {
                var newPasswordHash = passwordService.HashPassword(data, password);
                repo.UpdatePassword(data.UserId, newPasswordHash, DateTime.UtcNow);
            }

            var mappedObj = mapper.Map<UserModel>(data);
            return mappedObj;
        }
    }
}
