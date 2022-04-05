using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Web;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace OneNoteExport.Model
{
	/// <summary>
	/// Classe contenant des méthodes pour exporter une page OneNote en Markdown.
	/// Dans chaque méthode, le code Markdown est écrit dans le flux passé en paramètre
	/// </summary>
	public static class PageToMarkdownHelper
	{
		private enum ElementKinds { None, Text, Image, Table, Code, InsertedFile, List, ToC }

		// Variables réinitialisées à chaque nouvelle page exportée
		private static StreamWriter _textWriter;
		private static Page _page;
		private static string _notebookDirPath; // Chemin complet du dossier d'exportation du bloc-notes (même nom que lui)
		private static string _sectionDirRelativePath; // Chemin relatif (% au bloc-notes) de la section contenant la page
		private static string _mdFileName; // nom du fichier Markdown avec extension
		private static string _imgDirName; // Nom des sous-dossiers contenant les images pour chaque section
		private static int _imgCount = 0;   // Compteur d'images

		#region Méthodes d'écriture de contenu dans le fichier
		/// <summary>
		/// Exporte une page OneNote en Markdown
		/// </summary>
		/// <param name="page">page OneNote à exporter</param>
		/// <param name="notebookDir">Chemin complet du dossier d'exportation du bloc-notes (même nom que lui)</param>
		/// <param name="sectionDir">Chemin relatif de la section qui contient la page (ex : Dev\BDD)</param>
		/// <param name="imgDirName">Nom des sous-dossiers pour les images</param>
		/// <param name="fileNamePrefix">Préfixe à appliquer au nom du fichier généré (optionnel)</param>
		public static void ExportPageToMarkdown(Page page, string notebookDir, string sectionDir, string imgDirName, string fileNamePrefix)
		{
			if (page.Items == null) return; // On n'exporte pas les pages vides

			// On initialise les champs privés utilisés dans les différentes méthodes
			_page = page;
			_notebookDirPath = notebookDir;
			_sectionDirRelativePath = sectionDir;
			_imgDirName = imgDirName;
			_imgCount = 0;

			// On construit le nom du fichier à partir du nom de la page en remplaçant
			// les espaces et les caractères non autorisés dans les noms de fichiers par des _
			string fileName = fileNamePrefix + page.name;
			_mdFileName = string.Join("_", fileName.Split(Path.GetInvalidFileNameChars())).Replace(' ', '_') + ".md";

			using (_textWriter = File.CreateText(Path.Combine(_notebookDirPath, _sectionDirRelativePath, _mdFileName)))
			{
				// Ecrit le cartouche yaml de la page
				string title = HttpUtility.HtmlDecode((page.Title.OE[0].Items[0] as TextRange).Value);
				_textWriter.WriteLine($"---\ntitle: \"{title}\"  \nauthor: \"Cyril Seguenot\"  \n---\n");

				// Transforme et écrit le contenu complet des elts outline de la page
				foreach (var po in page.Items)
				{
					if (po is Outline outline)
					{
						WriteOEChildrenContent(outline.OEChildren[0]);
					}
				}
			}
		}

		// Ecrit le contenu d'un elt OEChildren dans la page
		private static void WriteOEChildrenContent(OEChildren oec)
		{
			for (int n = 0; n < oec.Items.Length; n++)
			{
				OE oe = (OE)oec.Items[n];

				// Tags
				string pref = string.Empty;
				for (int t = 0; t < oe.Tags?.Length; t++)
				{
					pref += GetPrefixForTagIndex(int.Parse(oe.Tags[t].index), oe.Tags[t].completed);
					_textWriter.Write(pref);
				}

				string titleMark = GetTitleMarkdown(oe.quickStyleIndex);

				ElementKinds writtenElt = ElementKinds.None;
				for (int i = 0; i < oe.Items.Length; i++)
				{
					if (oe.Items[i] == null) continue;

					// Comme on ne connait pas le type de l'elt,
					// chaque méthodes d'écriture teste son type
					// et la première capable de le prendre en charge l'écrit dans le fichier

					// Texte
					writtenElt = WriteText(oe.Items[i], titleMark: titleMark, bold: pref.Contains("**"));
					if (writtenElt != ElementKinds.None) continue;

					// Image
					writtenElt = WriteImage(oe.Items[i]);
					if (writtenElt != ElementKinds.None) continue;

					// Tableau
					writtenElt = WriteTable(oe.Items[i]);
					if (writtenElt != ElementKinds.None) continue;

					// Fichier inséré
					writtenElt = WriteInsertedFile(oe.Items[i]);
				}

				// On écrit l'éventuelle liste enfant du noeud écrit précédemment
				// (ce qui peut rappeler la méthode actuelle si un item possède un elt OEChildren)
				if (writtenElt != ElementKinds.ToC)
					WriteListContent(oe);
			}
		}

		// Ecrit un texte dans la page en supprimant les balises HTML et en
		// ajoutant éventuellement une puce, une marque de titre et du gras 
		private static ElementKinds WriteText(object obj, string bullet = "", string titleMark="", bool bold=false)
		{
			TextRange tr = obj as TextRange;
			if (tr == null) return ElementKinds.None;

			// On n'écrit pas l'éventuel sommaire
			if (tr.Value == ("<span\nstyle='font-weight:bold'>Sommaire</span>") || 
				tr.Value.Contains("<span\nstyle='font-weight:bold'>Table of Contents</span>"))
				return ElementKinds.ToC;

			string line = RemoveHtmlTags(HyperlinksToMarkdown(tr.Value)).Trim();
			
			if (bold) line = $"{line.Trim('\n')}**";
			string eol = bullet != string.Empty ? string.Empty : "  ";

			if (line == string.Empty)
				_textWriter.WriteLine();
			else
				_textWriter.WriteLine($"{bullet}{titleMark}{line}{eol}");

			return ElementKinds.Text;
		}

		// Exporte une image et écrit son lien dans la page
		private static ElementKinds WriteImage(object obj)
		{
			Image img = obj as Image;
			if (img == null) return ElementKinds.None;

			GetImagePathes(img, out string imgFullPath, out string imgRelativePath);

			// Transforme le tableau de bytes en images et l'enregistre
			File.WriteAllBytesAsync(imgFullPath, img.Item as byte[]);

			// Ajoute un lien vers l'image dans la page
			_textWriter.WriteLine($"![{Path.GetFileName(imgRelativePath)}]({imgRelativePath})");

			return ElementKinds.Image;
		}

		// Ecrit le contenu d'un tableau dans la page
		private static ElementKinds WriteTable(object obj)
		{
			// Si l'objet n'est pas un tableau, on ne va pas plus loin
			Table tbl = obj as Table;
			if (tbl == null) return ElementKinds.None;

			// Le StringWriter permet de travailler en mémoire et donc d'aller plus vite
			StringWriter writer = new StringWriter();

			// Si le tableau a une seule cellule, on le traite comme un extrait de code
			if (tbl.Columns.Length * tbl.Rows.Length == 1)
			{
				OEChildrenToText(tbl.Rows[0].Cells[0].OEChildren[0], writer);
				_textWriter.Write($"\n```csharp\n{writer}\n```\n");
				return ElementKinds.Code;
			}

			writer.NewLine = "<br>";
			// On construit la première ligne du tableau
			RowToMarkdown(tbl.Rows[0], writer);

			// ...puis la ligne qui sépare l'en-tête du corps
			for (int c = 0; c < tbl.Columns.Length; c++)
				writer.Write("|---");
			writer.Write("|\n");

			// ...puis les autres lignes
			for (int r = 1; r < tbl.Rows.Length; r++)
				RowToMarkdown(tbl.Rows[r], writer);

			_textWriter.WriteLine(writer.ToString());

			return ElementKinds.Table;
		}

		// Ecrit le lien d'un fichier insérée dans la page
		private static ElementKinds WriteInsertedFile(object obj)
		{
			InsertedFile file = obj as InsertedFile;
			if (file == null) return ElementKinds.None;

			_textWriter.WriteLine($"[{file.preferredName}](file:///{file.pathSource})\n");
			//System.Diagnostics.Debug.WriteLine($"Fichier incorporé dans {_mdFileRelativePath}");
			return ElementKinds.InsertedFile;
		}

		// Ecrit les items de liste de l'élément OE passé en paramètre
		private static ElementKinds WriteListContent(OE oe)
		{
			if (oe.OEChildren == null) return ElementKinds.None;

			_textWriter.WriteLine();
			string line;
			foreach (var obj in oe.OEChildren[0].Items)
			{
				OE listItem = obj as OE;
				if (listItem != null)
				{
					foreach (var li in listItem.Items)
					{
						string bullet = "- ";
						if (listItem.List?.Item is Number)
							bullet = ((Number)listItem.List.Item).text + " ";

						// NB/ Même si ce serait possible, on ne gère pas les indicateurs ni les titres dans les puces,
						// car cela a vraiment peu d'intérêt et ne ferait que ralentir le traitement
						if (WriteText(li, bullet: bullet) != ElementKinds.None) continue;
						WriteImage(li);
					}

					if (listItem.OEChildren != null)
					{
						if (listItem.List?.Item is TextRange)
							WriteOEChildrenContent(listItem.OEChildren[0]);
					}
					continue;
				}
			}
			_textWriter.WriteLine();
			return ElementKinds.List;
		}
		#endregion

		#region Méthodes utilitaires

		// Construit et renvoie le chemin absolu d'une image et son chemin relatif par rapport au fichier Markdown
		// Le chemin relatif utilise le séparateur /, comme demandé par le format Markdown
		private static void GetImagePathes(Image img, out string imgFullPath, out string imgRelativePath)
		{
			// On construit le nom de l'image à partir du nom du fichier md, auquel on ajoute un N° (ex:  SQL_Server-1.png)
			string imgName = $"{Path.GetFileNameWithoutExtension(_mdFileName)}-{++_imgCount}.{img.format}";

			// Chemin complet (ex : D:\Temp\ExportOneNote\Dev\BDD\_images\SQL_Server-1.png)
			imgFullPath = Path.Combine(_notebookDirPath, _sectionDirRelativePath, _imgDirName, imgName);

			// Chemin relatif (ex : _images/SQL_Server-1.png)
			imgRelativePath = $"{_imgDirName}/{imgName}";
		}

		// Construit le code Markdown représentant la ligne de tableau et l'ajoute au StringWriter
		private static void RowToMarkdown(Row row, StringWriter writer)
		{
			for (int c = 0; c < row.Cells.Length; c++)
			{
				writer.Write("| ");
				OEChildrenToText(row.Cells[c].OEChildren[0], writer);
				writer.Write(' ');
			}
			writer.Write("|\n");
		}

		// Obtient le contenu textuel d'un elt OEChildren et l'ajoute au StringWriter
		private static void OEChildrenToText(OEChildren oec, StringWriter writer)
		{
			foreach (var item in oec.Items)
			{
				OE oe = (OE)item;

				// On récupère déjà le texte du premier niveau...
				for (int i = 0; i < oe.Items.Length; i++)
				{
					if (oe.Items[i] == null) continue;

					TextRange tr = oe.Items[i] as TextRange;
					if (tr != null)
					{
						writer.WriteLine(RemoveHtmlTags(HyperlinksToMarkdown(tr.Value)));
						continue;
					}

					Image img = oe.Items[i] as Image;
					if (img != null)
					{
						GetImagePathes(img, out string imgFullPath, out string imgRelativePath); ;
						writer.Write($"![{Path.GetFileName(imgRelativePath)}]({imgRelativePath})");
						continue;
					}

					InsertedFile file = oe.Items[i] as InsertedFile;
					if (file != null)
					{
						writer.WriteLine($"[{file.preferredName}]({file.pathSource})");
						continue;
					}
				}

				// ... puis celui des niveaux en-dessous, de façon récursive
				for (int i = 0; i < oe.Items.Length; i++)
				{
					OE oechild = oe.Items[i] as OE;
					TextRange tr = oechild?.List?.Item as TextRange;
					if (tr != null)
					{
						writer.Write(RemoveHtmlTags(tr.Value));
					}

					if (oe.OEChildren != null)
					{
						OEChildrenToText(oe.OEChildren[0], writer);
					}
				}
			}
		}

		// Renvoie le préfixe markdown de titre correspondant au style dont l'indice est passé en paramètre
		private static string GetTitleMarkdown(string strIndex)
		{
			if (!int.TryParse(strIndex, out int index)) return String.Empty;

			string prefix = String.Empty;
			QuickStyleDef[] styleDefs = _page.QuickStyleDef;

			if (Regex.Match(styleDefs[index].name, @"^h\d$").Success)
			{
				prefix = new string('#', styleDefs[index].name[1] - 48) + " ";
			}

			return prefix;
		}

		// Renvoie un équivalent Markdown ou texte de l'indicateur dont l'indice est passé en paramètre
		private static string GetPrefixForTagIndex(int index, bool completed = false)
		{
			string prefix = string.Empty;
			TagDef[] tagDefs = _page.TagDef;

			switch (tagDefs[index].name)
			{
				case "À faire":
					prefix = completed ? "- [x] " : "- [ ] ";
					break;
				case "Important":
					prefix = "> ";
					break;
				case "Critique":
					prefix = "> **⚠ ";
					break;
				case "Question":
					prefix = "❓ ";
					break;
				case "Commentaire":
					prefix = "💬 ";
					break;
				default:
					break;
			}

			return prefix;
		}

		// Transforme les liens hypertexte présents dans la chaîne passée en paramètre du format HTML au format Markdown
		private static string HyperlinksToMarkdown(string line)
		{
			string res;
			if (line.Contains("href="))
			{
				res = Regex.Replace(line, @"<a\nhref=""(?<url>[^""]*)""[^>]*>(?<titre>[^<]*)</a>",
							  "[${titre}](${url})", RegexOptions.IgnoreCase);
			}
			else res = line;

			return res;
		}

		// Supprime les elts html dans la chaîne passée en paramètre, en gardant uniquement leur contenu textuel
		private static string RemoveHtmlTags(string line)
		{
			// Suppression des elts HTML
			string res = Regex.Replace(line, @"<[^>]*>", string.Empty);

			// Remplacement des entités HTML par les caractères correspondants
			res = HttpUtility.HtmlDecode(res);

			return res;
		}
		#endregion
	}
}
