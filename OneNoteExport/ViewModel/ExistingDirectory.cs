using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace OneNoteExport.ViewModel
{
	public class ExistingDirectory : ValidationAttribute
	{
		protected override ValidationResult? IsValid(object? value, ValidationContext context)
		{
			if (value != null)
			{
				if (!Directory.Exists(value.ToString()))
				{
					var errorMessage = FormatErrorMessage(context.DisplayName);
					return new ValidationResult(errorMessage, new string[] { context.MemberName });
				}
			}
			return ValidationResult.Success;
		}
	}
}
