using System.Reflection;
using System.Runtime.CompilerServices;
using Yaesu_Web_Control.Models;
using Yaesu_Web_Control.Pages;
using Yaesu_Web_Control.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Xunit;

namespace YaesuWebControl.Tests;

// Radio-S: the Radio page at a second address, with sliders for the small knobs.
public class RadioSViewTests
{
    private static RadioPanelModel At(string? path)
    {
        var page = (RadioPanelModel)RuntimeHelpers.GetUninitializedObject(typeof(RadioPanelModel));
        if (path is not null)
        {
            var http = new DefaultHttpContext();
            http.Request.Path = path;
            page.PageContext = new PageContext { HttpContext = http };
        }
        return page;
    }

    private static string? KeyOf(RadioPanelModel page) =>
        (string?)typeof(RadioPanelModel).GetProperty("ViewKey", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(page);

    [Theory]
    [InlineData("/radio", false, AppViews.Radio)]
    [InlineData("/radio-s", true, AppViews.RadioS)]
    [InlineData("/Radio-S/", true, AppViews.RadioS)]
    [InlineData(null, false, AppViews.Radio)]
    public void TheAddressChoosesTheSlidersAndTheViewRemembered(string? path, bool sliders, string key)
    {
        var page = At(path);
        Assert.Equal(sliders, page.Sliders);
        Assert.Equal(key, KeyOf(page));
    }

    [Fact]
    public void ItIsInTheViewsList()
    {
        Assert.Equal("/radio-s", AppViews.For("radio-s").Path);
        Assert.Equal("Radio-S", AppViews.ForPath("/radio-s")!.Label);
        Assert.Equal(AppViews.Radio, AppViews.ForPath("/radio")!.Key);
    }
}
