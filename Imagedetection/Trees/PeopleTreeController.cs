using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Actions;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models.Trees;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Trees;
using Umbraco.Cms.Web.BackOffice.Trees;
using Umbraco.Extensions;
using Umbraco.Cms.Web.Common.Attributes;

namespace Imagedetection.Trees;

[Tree("peopleSection", "peopleTree", TreeTitle = "People Management", TreeGroup = "peopleGroup", SortOrder = 1)]
[PluginController("PeopleSection")]
public class PeopleTreeController : TreeController
{
    private readonly IMenuItemCollectionFactory _menuItemCollectionFactory;

    public PeopleTreeController(ILocalizedTextService localizedTextService,
        UmbracoApiControllerTypeCollection umbracoApiControllerTypeCollection,
        IMenuItemCollectionFactory menuItemCollectionFactory,
        IEventAggregator eventAggregator)
        : base(localizedTextService, umbracoApiControllerTypeCollection, eventAggregator)
    {
        _menuItemCollectionFactory = menuItemCollectionFactory ?? throw new ArgumentNullException(nameof(menuItemCollectionFactory));
    }

    protected override ActionResult<TreeNodeCollection> GetTreeNodes(string id, FormCollection queryStrings)
    {
        var nodes = new TreeNodeCollection();

        // This is a single node tree, so we don't need to create child nodes
        // The content will be displayed in the root node view

        return nodes;
    }

    protected override ActionResult<MenuItemCollection> GetMenuForNode(string id, FormCollection queryStrings)
    {
        var menu = _menuItemCollectionFactory.Create();

        if (id == Constants.System.Root.ToInvariantString())
        {
            // Add refresh menu item for the root node
            menu.Items.Add(new RefreshNode(LocalizedTextService, true));
        }

        return menu;
    }

    protected override ActionResult<TreeNode?> CreateRootNode(FormCollection queryStrings)
    {
        var rootResult = base.CreateRootNode(queryStrings);
        if (!(rootResult.Result is null))
        {
            return rootResult;
        }

        var root = rootResult.Value;

        // Set the icon for the people section
        root.Icon = "icon-users";
        
        // Set to false for a single node tree (no children)
        root.HasChildren = false;
        
        // Set the route path to our custom view
        root.RoutePath = string.Format("{0}/{1}/{2}", "peopleSection", "peopleTree", "overview");
        
        // Set the menu URL to null since we don't need a menu for the root
        root.MenuUrl = null;

        return root;
    }
} 