using Microsoft.Office.Interop.OneNote;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using System.Xml.Serialization;

namespace OneNoteExport.Model
{
	internal static class OneNoteDAL
	{
		public const string IMG_DIR_NAME = "_images";

		#region méthodes publiques

		// Obtient la liste des blocs-notes
		public static Notebook[]? GetNotebooks(Application oneNoteApp)
		{
			XmlSerializer deserializer = new XmlSerializer(typeof(NotebooksColl));

			oneNoteApp.GetHierarchy(null, HierarchyScope.hsNotebooks, out string strXML);
			return XMLDeserialize<NotebooksColl>(strXML)?.Notebooks;
		}

		// Obtient le bloc-notes correspondant à l'ID passé en paramètre
		public static Notebook? GetNotebook(Application oneNoteApp, string Id)
		{
			return GetNotebooks(oneNoteApp)?.FirstOrDefault(n => n.ID == Id);
		}

		// Obtient la structure du bloc-notes dont l'id est passé en paramètre
		// (noms et caratéristiques des groupes de sections, sections et éventuellement pages)
		public static Notebook? GetNotebookStructure(Application oneNoteApp, string id, bool includePages = false)
		{
			oneNoteApp.GetHierarchy(id, includePages ? HierarchyScope.hsPages : HierarchyScope.hsSections, out string strXML);

			return XMLDeserialize<Notebook>(strXML);
		}

		/// <summary>
		/// Exporte le contenu complet d'un bloc-notes en créant une arborescence de dossiers pour le bloc-notes,
		/// ses groupes de sections et ses sections. Chaque page génère un fichier Markdown.
		/// Les images sont stockées dans des sous-dossier _images de chaque section.
		/// </summary>
		/// <param name="id">id du bloc-notes</param>
		/// <param name="exportDirPath">Chemin complet du dossier d'exportation (un sous-dossier sera créé pour le bloc-notes)</param>
		/// <returns>Nombre de sections et pages exportées + liste d'erreurs</returns>
		public static (int sectionsCnt, int pagesCnt, int errorsCnt)
			ExportNotebook(Application oneNoteApp, string id, string exportDirPath)
		{
			int exportedSectionssCount = 0, exportedPagesCount = 0;
			List<string> errors = new();

			// récupère la structure du bloc-notes
			Notebook? notebook = GetNotebookStructure(oneNoteApp, id, true);
			if (notebook == null) return (0, 0, 0);

			// Exporte les pages des sections hors groupe s'il y en a
			if (notebook.Sections != null)
			{
				foreach (Section section in notebook.Sections)
				{
					ExportSection(section);
				}
			}

			// Exporte les pages des sections de chaque groupe
			if (notebook.SectionGroups != null)
			{
				foreach (SectionGroup group in notebook.SectionGroups)
				{
					foreach (Section section in group.Sections)
					{
						ExportSection(section, group.name);
					}
				}
			}

			// Si certaines pages n'ont pas été exportées, on écrit leurs chemins dans un journal d'erreurs
			if (errors.Any())
				File.WriteAllLines(Path.Combine(exportDirPath, "erreurs.txt"), errors);

			// Méthode locale pour exporter les pages d'une section dans un dossier
			void ExportSection(Section section, string groupName = "")
			{
				if (section.isInRecycleBin || section.Pages == null) return;

				exportedSectionssCount++;
				string parentPageName = string.Empty;
				foreach (Page page in section.Pages)
				{
					if (page.isInRecycleBin) continue;

					// On préfixe le nom d'une sous-page par celui de sa parente pour ne pas perdre le lien 
					string prefix = string.Empty;
					if (int.TryParse(page.pageLevel, out int level) && level > 1)
						prefix = parentPageName + "-";
					else
						parentPageName = page.name;

					// On exporte la page en fichier Markdown
					var infos = new PageInfos(page.ID, notebook.name, groupName, section.name);

					try
					{
						ExportPage(oneNoteApp, exportDirPath, infos, prefix);
						exportedPagesCount++;
					}
					catch (Exception)
					{
						// quelle que soit l'erreur, on la journalise pour continuer à traite les autres pages
						errors.Add($"groupe {groupName}, section {section.name}, page {page.name}");
					}
				}
			}

			return (exportedSectionssCount, exportedPagesCount, errors.Count);
		}

		/// <summary>
		/// Exporte une page identifiée par son Id dans un fichier Markdown du nom de la page,
		/// dans le dossier spécifié via les chemins du bloc-notes et de la section.
		/// </summary>
		/// <param name="oneNoteApp">objet représentant l'appli OneNote</param>
		/// <param name="exportDirPath">dossier d'exportation</param>
		/// <param name="infos"></param>
		/// <param name="fileNamePrefix">préfixe à ajouter au nom du fichier (optionnel)</param>
		/// /// <exception cref="FileFormatException">si le format de la page est incorrect</exception>
		public static void ExportPage(Application oneNoteApp, string exportDirPath, PageInfos infos, string fileNamePrefix = "")
		{
			oneNoteApp.GetPageContent(infos.Id, out string strXML, PageInfo.piAll);
			var page = XMLDeserialize<Page>(strXML);
			if (page == null) throw new FileFormatException(); ;

			// Crée les sous-dossiers pour le groupe, la section et les images, s'ils n'existent pas déjà
			// en remplaçant les espaces par des _ sauf dans le dossier racine d'exportation
			string notebookDir = Path.Combine(exportDirPath, infos.Notebook.Replace(' ', '_'));
			string sectionDir = Path.Combine(infos.Group, infos.Section).Replace(' ', '_');
			Directory.CreateDirectory(Path.Combine(notebookDir, sectionDir, IMG_DIR_NAME));

			PageToMarkdownHelper.ExportPageToMarkdown(page, notebookDir, sectionDir, IMG_DIR_NAME, fileNamePrefix);
		}

		/// <summary>
		/// Récupère les infos de la première page dont le titre correspond à celui passé en paramètre
		/// </summary>
		/// <param name="oneNoteApp"></param>
		/// <param name="pageTitle">titre de la page à trouver</param>
		/// <returns>Objet contenant les infos de la page</returns>
		/// <exception cref="FileFormatException">si le format des blocs-notes est incorrect</exception>
		/// <exception cref="ArgumentException">si le titre recherché ne correspopnd à aucune page</exception>
		public static PageInfos GetPageInfosFromTitle(Application oneNoteApp, string pageTitle)
		{
			// Récupère la hiérarchie de pages de l'ensemble des blocs-notes sous forme de doc XML
			oneNoteApp.GetHierarchy(null, HierarchyScope.hsPages, out string xmlHierarchy);
			if (xmlHierarchy == null) throw new FileFormatException();

			// Charge ce flux dans un document
			XNamespace one = "http://schemas.microsoft.com/office/onenote/2013/onenote";
			XDocument doc = XDocument.Parse(xmlHierarchy);

			//File.WriteAllText(Path.Combine(exportDirPath, "OneNoteHierarchy.xml"), xmlHierarchy);

			XElement? el;
			string pageId = "";

			// Recherche la page de titre donné
			el = doc.Descendants(one + "Page").Where(a => a?.Attribute("name")?.Value == pageTitle).FirstOrDefault();
			if (el == null) throw new ArgumentException();

			// Récupère son id
			pageId = el.Attribute("ID")?.Value ?? throw new FileFormatException();

			// Récupère sa section et le nom de sa section
			XElement? section = el.Ancestors(one + "Section").FirstOrDefault();
			string? sectionName = section?.Attribute("name")?.Value;

			if (section == null || sectionName == null)
				throw new FileFormatException();

			// Récupère son éventuel groupe de sections
			XElement? group = section.Ancestors(one + "SectionGroup").FirstOrDefault();
			string? groupName = group?.Attribute("name")?.Value;

			if (group == null || groupName == null)
				throw new FileFormatException();

			el = group ?? section;

			// Récupère son bloc-notes
			XElement? notebook = el.Ancestors(one + "Notebook").FirstOrDefault();
			string? notebookName = notebook?.Attribute("name")?.Value.Replace(' ', '_');
			if (notebook == null || notebookName == null)
				throw new FileFormatException();

			return new PageInfos(pageId, notebookName, groupName, sectionName);
		}

		#endregion

		#region Méthodes privées
		// Désérialise le flux xml passé en paramètre en classe de type T
		private static T? XMLDeserialize<T>(string input)
		{
			XmlSerializer deserializer = new XmlSerializer(typeof(T));
			using (var sr = new StringReader(input))
			{
				return (T?)deserializer.Deserialize(sr);
			}
		}

		#endregion
	}

	public record class PageInfos(string Id, string Notebook, string Group, string Section);
}
