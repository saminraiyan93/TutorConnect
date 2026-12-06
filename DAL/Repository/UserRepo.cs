using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DAL.EF;
using DAL.EF.Tables;

namespace DAL.Repository
{
    public class UserRepo
    {
        TutorConnectContext db;
        public UserRepo(TutorConnectContext db)
        {
            this.db = db;
        }

        public List<User> GetAllUsers()
        {
            return db.Users.ToList();
        }

        public User GetUserById(int id)
        {
            var data = db.Users.Find(id);
            return data;
        }

        public bool EmailExists(string email, int userId)
        {
            return db.Users.Any(u => u.Email.ToLower() == email.ToLower() && u.UserId != userId);
        }

        public bool IsAccountActive(int id)
        {
            var user = db.Users.Find(id);
            if (user == null)
            {
                return false;
            }

            if (user.AccountStatus == "Restricted" &&
                user.RestrictedUntil.HasValue &&
                user.RestrictedUntil.Value <= DateTime.UtcNow)
            {
                user.AccountStatus = "Active";
                user.RestrictedUntil = null;
                user.UpdatedAt = DateTime.UtcNow;
                db.SaveChanges();
            }

            return user.AccountStatus == "Active";
        }

        public bool CreateUser(User user)
        {
            var data = db.Users.Add(user);
            return db.SaveChanges() > 0;
        }

        public bool UpdateUser(User user)
        {
            var exUser = db.Users.Find(user.UserId);

            if(exUser == null)
            {
                return false;
            }

            exUser.UserName = user.UserName;
            exUser.Email = user.Email;
            exUser.Role = user.Role;
            exUser.AccountStatus = user.AccountStatus;
            exUser.UpdatedAt = user.UpdatedAt;
            return db.SaveChanges() > 0;
        }

        public bool UpdatePassword(int userId, string passwordHash, DateTime updatedAt)
        {
            var user = db.Users.Find(userId);

            if (user == null)
            {
                return false;
            }

            user.Password = passwordHash;
            user.UpdatedAt = updatedAt;
            return db.SaveChanges() > 0;
        }

        public bool DeleteUser(int id)
        {
            var data = db.Users.Find(id);
            db.Users.Remove(data);
            return db.SaveChanges() > 0;
        }


        public User GetUserByEmail(string email)
        {
            var user = db.Users.FirstOrDefault(u => u.Email == email);
            if (user != null &&
                user.AccountStatus == "Restricted" &&
                user.RestrictedUntil.HasValue &&
                user.RestrictedUntil.Value <= DateTime.UtcNow)
            {
                user.AccountStatus = "Active";
                user.RestrictedUntil = null;
                user.UpdatedAt = DateTime.UtcNow;
                db.SaveChanges();
            }

            return user;
        }
    }
}
