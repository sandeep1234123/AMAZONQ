using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Genus.IoT.Essentials.Helper
{
    public static class MaskingHelper
    {
        public enum MaskType
        {
            Email,
            Mobile,
            Name,
            Address
        }

        public static string Mask(string input, MaskType type)
        {
            if (string.IsNullOrWhiteSpace(input))
                return input;

            switch (type)
            {
                case MaskType.Email:
                    return MaskEmail(input);

                case MaskType.Mobile:
                    return MaskMobile(input);

                case MaskType.Name:
                    return MaskName(input);

                case MaskType.Address:
                    return MaskAddress(input);

                default:
                    return input;
            }
        }

        private static string MaskEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email) || !email.Contains("@"))
                return email;

            var parts = email.Split('@');
            var username = parts[0];
            var domain = parts[1];

            if (username.Length <= 4)
            {
                return username[0] + new string('*', username.Length - 1) + "@" + domain;
            }

            string visibleStart = username.Substring(0, 2);
            string visibleEnd = username.Substring(username.Length - 2);
            string maskedMiddle = new string('*', username.Length - (visibleStart.Length + visibleEnd.Length));

            return $"{visibleStart}{maskedMiddle}{visibleEnd}@{domain}";
        }

        private static string MaskMobile(string mobile)
        {
            if (string.IsNullOrWhiteSpace(mobile))
                return mobile;

            mobile = new string(mobile.Where(char.IsDigit).ToArray());

            if (mobile.Length <= 4)
                return new string('*', mobile.Length);

            string visiblePart = mobile.Substring(mobile.Length - 4);
            return new string('*', mobile.Length - 4) + visiblePart;
        }

        private static string MaskName(string name)
        {
            name = name.Trim();

            if (name.Length <= 2)
                return name[0] + "*";

            // Show first and last char
            string visibleStart = name.Substring(0, 1);
            string visibleEnd = name.Substring(name.Length - 1);

            string masked = new string('*', name.Length - 2);

            return visibleStart + masked + visibleEnd;
        }

        private static string MaskAddress(string address)
        {
            address = address.Trim();

            if (address.Length <= 6)
                return new string('*', address.Length);

            // Show first 3 chars and last 3 chars
            string visibleStart = address.Substring(0, 3);
            string visibleEnd = address.Substring(address.Length - 3);

            string masked = new string('*', address.Length - 6);

            return visibleStart + masked + visibleEnd;
        }

    }

}

