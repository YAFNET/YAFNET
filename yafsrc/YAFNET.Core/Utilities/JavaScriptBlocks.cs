/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
 * https://www.yetanotherforum.net/
 *
 * Licensed to the Apache Software Foundation (ASF) under one
 * or more contributor license agreements.  See the NOTICE file
 * distributed with this work for additional information
 * regarding copyright ownership.  The ASF licenses this file
 * to you under the Apache License, Version 2.0 (the
 * "License"); you may not use this file except in compliance
 * with the License.  You may obtain a copy of the License at

 * https://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

using System.Web;

namespace YAF.Core.Utilities;

/// <summary>
/// The inline scripts of the pages (registered with the inline elements of the board context or written into the
/// page); the texts in them are encoded for JavaScript strings.
/// </summary>
public static class JavaScriptBlocks
{
    /// <summary>
    /// Creates the JS that sets up the push notifications of the browser (the Subscriptions class) with the localized
    /// texts it shows.
    /// </summary>
    /// <param name="textAppInstalled">The text when the app is installed.</param>
    /// <param name="textSubscribed">The text when the push notifications are subscribed.</param>
    /// <param name="textBrowserNotSupported">The text when the browser has no push notifications.</param>
    /// <param name="textIosHandling">The text how to get the push notifications on iOS (add the app to the home screen).</param>
    /// <param name="textStopped">The text when the push notifications are stopped.</param>
    /// <param name="textNotificationsBlocked">The text when the notifications are blocked in the browser.</param>
    /// <param name="textNotificationsBlockedMobile">The text when the notifications are blocked on a mobile device.</param>
    /// <param name="textRequestingPermission">The text while the permission is requested.</param>
    /// <param name="textPermissionGranted">The text when the permission is granted.</param>
    /// <param name="textPermissionDenied">The text when the permission is denied.</param>
    /// <param name="textPermissionDeniedMobile">The text when the permission is denied on a mobile device.</param>
    /// <param name="textPermissionDismissed">The text when the permission request is dismissed.</param>
    /// <returns>The JS.</returns>
    public static string CreateSubscriptionsJs(
        string textAppInstalled,
        string textSubscribed,
        string textBrowserNotSupported,
        string textIosHandling,
        string textStopped,
        string textNotificationsBlocked,
        string textNotificationsBlockedMobile,
        string textRequestingPermission,
        string textPermissionGranted,
        string textPermissionDenied,
        string textPermissionDeniedMobile,
        string textPermissionDismissed)
    {
        return $$"""
                  document.addEventListener('DOMContentLoaded', function () {
                  	const _ = new Subscriptions("{{JsEncode(textAppInstalled)}}",
                  	                            "{{JsEncode(textSubscribed)}}",
                  	                            "{{JsEncode(textBrowserNotSupported)}}",
                  	                            "{{JsEncode(textIosHandling)}}",
                  	                            "{{JsEncode(textStopped)}}",
                  	                            "{{JsEncode(textNotificationsBlocked)}}",
                  	                            "{{JsEncode(textNotificationsBlockedMobile)}}",
                  	                            "{{JsEncode(textRequestingPermission)}}",
                  	                            "{{JsEncode(textPermissionGranted)}}",
                  	                            "{{JsEncode(textPermissionDenied)}}",
                  	                            "{{JsEncode(textPermissionDeniedMobile)}}",
                  	                            "{{JsEncode(textPermissionDismissed)}}");
                  });
                  
                  """;
    }

    /// <summary>
    /// Gets the multi quote button JS, the checked state of the button (btn-check) shows if the post is selected,
    /// the selection is stored in the session, if that fails the button is reset.
    /// </summary>
    public static string MultiQuoteButtonJs =>
        """
          function handleMultiQuoteButton(button, msgId, tpId) {
              const multiQuoteButton = {};
              multiQuoteButton.ButtonId = button.id;
              multiQuoteButton.IsMultiQuoteButton = button.checked;
              multiQuoteButton.MessageId = msgId;
              multiQuoteButton.TopicId = tpId;

              fetch("/api/MultiQuote/HandleMultiQuote",
                      {
                          method: "POST",
                          body: JSON.stringify(multiQuoteButton),
                          headers: {
                              "Accept": "application/json",
                              "Content-Type": "application/json;charset=utf-8",
                              "RequestVerificationToken": document.querySelector('input[name="__RequestVerificationToken"]').value
                          }
                      }).then(res => {
                          if (!res.ok) {
                              throw new Error(res.statusText);
                          }
                      }).catch(function(error) {
                          button.checked = !multiQuoteButton.IsMultiQuoteButton;
                          errorLog(error);
                      });
          }
          """;

    /// <summary>
    /// Gets the script of the tags select of a topic: a Choices.js select that searches the tags of the board, allows
    /// new tags and stores the selected tags comma separated in a hidden field.
    /// </summary>
    /// <param name="inputId">
    /// The id of the select.
    /// </param>
    /// <param name="hiddenId">The id of the hidden field with the selected tags.</param>
    /// <param name="placeHolder">
    /// The placeholder for the select
    /// </param>
    /// <returns>
    /// The script.
    /// </returns>
    public static string GetBoardTagsJs(string inputId, string hiddenId, string placeHolder)
    {
        return $$"""
                  var tagsSelect = new Choices('#{{inputId}}', {
                          allowHTML: false,
                          addChoices: true,
                          shouldSort: false,
                          removeItemButton: true,
                          placeholderValue: '{{JsEncode(placeHolder)}}',
                          classNames: { containerOuter: ['choices', 'w-100'] },
                          resetScrollPosition: false,
                          callbackOnCreateTemplates: createTagsSelectTemplates
                        });
                        
                        var query = {
                      TopicId: {{BoardContext.Current.PageTopicID}},
                      PageSize: 0,
                      Page: 0,
                      SearchTerm: ""
                  };
                  
                  const hiddenField = document.getElementById("{{hiddenId}}");
                  
                  if (hiddenField.value.length > 0) {
                      tagsSelect.setValue(hiddenField.value.split(','));
                  }

                  ["addItem","removeItem"].forEach(function (e) {
                      tagsSelect.passedElement.element.addEventListener(e, function (event) {
                          hiddenField.value = tagsSelect.getValue().map(x => x.value).join();
                      });
                  });
                 

                  tagsSelect.passedElement.element.addEventListener("search", function (event) {
                  
                      if (event.detail.value.length > 2) {
                          var query = {
                              ForumId: 0,
                              TopicId: 0,
                              PageSize: 15,
                              Page: 0,
                              SearchTerm: event.detail.value
                          };
                          tagsSelect.setChoices(function () { return loadChoiceOptions(query, "/api/Tags/GetBoardTags") }, "value", "label", true);
                  
                      }
                  });

                  tagsSelect.passedElement.element.addEventListener("showDropdown", function () {
                      var listBox = tagsSelect.choiceList.element;
                      listBox.addEventListener("scroll", function () {
                  
                          const scrollableHeight = listBox.scrollHeight - listBox.clientHeight
                  
                          if (listBox.scrollTop >= scrollableHeight) {
                              const resultsPerPage = 15 * 2,
                                  choices = tagsSelect._store.choices,
                  
                                  lastItem = choices[choices.length - 1],
                  
                                  currentPage = lastItem.customProperties.page,
                  
                                  total = lastItem.customProperties.page == 0
                                      ? tagsSelect._store.choices.length
                                      : resultsPerPage;
                  
                  
                              if (total < lastItem.customProperties.total) {
                                  var query = {
                                      ForumId: 0,
                                      TopicId: 0,
                                      PageSize: 15,
                                      Page: currentPage + 1,
                                      SearchTerm: ""
                                  };
                  
                                  tagsSelect.setChoices(function () { return loadChoiceOptions(query, "/api/Tags/GetBoardTags") }, "value", "label", false);
                              }
                          }
                      });
                  });

                  """;
    }

    /// <summary>
    /// Gets the script that shows the last selected tab of a page (stored in a hidden field, <c>View1</c> by default)
    /// and stores the tab the user selects.
    /// </summary>
    /// <param name="tabId">The id of the tab list.</param>
    /// <param name="hiddenId">The id of the hidden field with the selected tab.</param>
    /// <returns>
    /// The script
    /// </returns>
    public static string BootstrapTabsLoadJs(string tabId, string hiddenId)
    {
        return $$"""
                 document.addEventListener("DOMContentLoaded", function () {
                     const selectedTab = document.getElementById("{{hiddenId}}"),
                         tabId = selectedTab.value !== "" ? selectedTab.value : "View1",
                         tab = new bootstrap.Tab('#{{tabId}} [data-bs-target="#' + tabId + '"]');
                 
                     tab.show();
                 
                     document.querySelectorAll('[data-bs-toggle="tab"]').forEach(tabEl => {
                         tabEl.addEventListener("click",
                             (e) => {
                                 var tabLink = e.target.dataset.bsTarget;
                                 
                                 selectedTab.value = tabLink.substring(1);
                             });
                     });
                 });
                 """;
    }

    /// <summary>
    /// Gets the script of the admin edit user page that loads the content of a tab when it is shown for the first time.
    /// </summary>
    /// <param name="area">The area of the forum (empty if the forum is not in an area).</param>
    /// <param name="userId">The id of the edited user.</param>
    /// <param name="editorJs">The script of the signature editor, run when the signature tab is loaded.</param>
    /// <returns>The script.</returns>
    public static string EditUserTabsLoadJs(string area, int userId, string editorJs)
    {
        var areaPath = area.IsSet() ? $"/{area}" : string.Empty;

        return $$"""
                   const currentTab = "#" + document.getElementById("LastTab").value,
                   editUserId = {{userId}};
                   
                   const params = new Proxy(new URLSearchParams(window.location.search), {
                     get: (searchParams, prop) => searchParams.get(prop),
                   });
                   
                   let page = params.p ? params.p : 1;
                               
                   function loadTab(tabName) {
                       var tab = document.getElementById(tabName.substring(1))
                       switch (tabName) {
                       case "#View1":
                           if (tab.innerHTML.length === 0) {
                               fetch("{{areaPath}}/Admin/EditUser/UsersInfo?userId=" + editUserId,
                                       {
                                           method: "GET",
                                           headers: {
                                               'RequestVerificationToken': document
                                                   .querySelector('input[name="__RequestVerificationToken"]').value
                                           }
                                       }).then(res => res.text())
                                   .then(response => {
                                       tab.innerHTML = response;
                                       loadSelectMenus();
                                   }).catch(function(error) {
                                       errorLog(error);
                                   });
                           }
                           break;
                       case "#View2":
                           if (tab.innerHTML.length === 0) {
                               fetch("{{areaPath}}/Admin/EditUser/UsersGroups?userId=" + editUserId,
                                       {
                                           method: "GET",
                                           headers: {
                                               'RequestVerificationToken': document
                                                   .querySelector('input[name="__RequestVerificationToken"]').value
                                           }
                                       }).then(res => res.text())
                                   .then(response => {
                                       tab.innerHTML = response;
                                   });
                           }
                           break;
                       case "#View3":
                           if (tab.innerHTML.length === 0) {
                               fetch("{{areaPath}}/Admin/EditUser/UsersProfile?userId=" + editUserId,
                                       {
                                           method: "GET",
                                           headers: {
                                               'RequestVerificationToken': document
                                                   .querySelector('input[name="__RequestVerificationToken"]').value
                                           }
                                       }).then(res => res.text())
                                   .then(response => {
                                       tab.innerHTML = response;
                                   });
                           }
                           break;
                       case "#View4":
                           if (tab.innerHTML.length === 0) {
                               fetch("{{areaPath}}/Admin/EditUser/UsersAvatar?userId=" + editUserId,
                                       {
                                           method: "GET",
                                           headers: {
                                               'RequestVerificationToken': document
                                                   .querySelector('input[name="__RequestVerificationToken"]').value
                                           }
                                       }).then(res => res.text())
                                   .then(response => {
                                       tab.innerHTML = response;
                                   });
                           }
                           break;
                       case "#View5":
                           if (tab.innerHTML.length === 0) {
                               fetch("{{areaPath}}/Admin/EditUser/UsersSignature?userId=" + editUserId,
                                       {
                                           method: "GET",
                                           headers: {
                                               'RequestVerificationToken': document
                                                   .querySelector('input[name="__RequestVerificationToken"]').value
                                           }
                                       }).then(res => res.text())
                                   .then(response => {
                                       tab.innerHTML = response;
                                       
                                       let editorScript = document.createElement('script');
                                      
                                       editorScript.innerHTML = '{{editorJs}}';
                                      
                                       document.body.appendChild(editorScript);
                                   });
                           }
                           break;
                       case "#View6":
                           if (tab.innerHTML.length === 0) {
                               fetch("{{areaPath}}/Admin/EditUser/UsersPoints?userId=" + editUserId,
                                       {
                                           method: "GET",
                                           headers: {
                                               'RequestVerificationToken': document
                                                   .querySelector('input[name="__RequestVerificationToken"]').value
                                           }
                                       }).then(res => res.text())
                                   .then(response => {
                                       tab.innerHTML = response;
                                   });
                           }
                           break;
                       case "#View7":
                           if (tab.innerHTML.length === 0) {
                               fetch("{{areaPath}}/Admin/EditUser/UsersChangePass?userId=" + editUserId,
                                       {
                                           method: "GET",
                                           headers: {
                                               'RequestVerificationToken': document
                                                   .querySelector('input[name="__RequestVerificationToken"]').value
                                           }
                                       }).then(res => res.text())
                                   .then(response => {
                                       tab.innerHTML = response;
                                   });
                           }
                           break;
                       case "#View8":
                           if (tab.innerHTML.length === 0) {
                               fetch("{{areaPath}}/Admin/EditUser/UsersSuspend?userId=" + editUserId,
                                       {
                                           method: "GET",
                                           headers: {
                                               'RequestVerificationToken': document
                                                   .querySelector('input[name="__RequestVerificationToken"]').value
                                           }
                                       }).then(res => res.text())
                                   .then(response => {
                                       tab.innerHTML = response;
                                   });
                           }
                           break;
                       case "#View9":
                           if (tab.innerHTML.length === 0) {
                               fetch("{{areaPath}}/Admin/EditUser/UsersKill?userId=" + editUserId,
                                       {
                                           method: "GET",
                                           headers: {
                                               'RequestVerificationToken': document
                                                   .querySelector('input[name="__RequestVerificationToken"]').value
                                           }
                                       }).then(res => res.text())
                                   .then(response => {
                                       tab.innerHTML = response;
                                   });
                           }
                           break;
                       case "#View10":
                           if (tab.innerHTML.length === 0) {
                               fetch("{{areaPath}}/Admin/EditUser/UsersSettings?userId=" + editUserId,
                                       {
                                           method: "GET",
                                           headers: {
                                               'RequestVerificationToken': document
                                                   .querySelector('input[name="__RequestVerificationToken"]').value
                                           }
                                       }).then(res => res.text())
                                   .then(response => {
                                       tab.innerHTML = response;
                                       
                                       loadSelectMenus();
                                   });
                           }
                           break;
                       case "#View11":
                           if (tab.innerHTML.length === 0) {
                               fetch("{{areaPath}}/Admin/EditUser/UsersAttachments?userId=" + editUserId + "&p=" + page,
                                       {
                                           method: "GET",
                                           headers: {
                                               'RequestVerificationToken': document
                                                   .querySelector('input[name="__RequestVerificationToken"]').value
                                           }
                                       }).then(res => res.text())
                                   .then(response => {
                                       tab.innerHTML = response;
                                   });
                           }
                           break;
                       }
                       
                       loadSelectMenus();
                   }
                   
                   document.addEventListener("DOMContentLoaded", function () {
                       loadTab(currentTab);
                   
                       document.querySelectorAll("button[data-bs-toggle=\"tab").forEach(button => {
                           var tab = button.dataset.bsTarget;

                           // the current tab is already loading, a second request replaced its content (and the changes made in it)
                           if (tab !== currentTab) {
                               loadTab(tab);
                           }
                       });
                   });
                   """;
    }

    /// <summary>
    /// Gets the script that switches the icon and text of the collapse buttons of the page (e.g. the details of the
    /// event log) when they are clicked.
    /// </summary>
    /// <param name="hideText">
    /// The text of an expanded button.
    /// </param>
    /// <param name="showText">
    /// The text of a collapsed button.
    /// </param>
    /// <returns>
    /// The script.
    /// </returns>
    public static string CollapseToggleJs(string hideText, string showText)
    {
        return $$"""
                  document.addEventListener("DOMContentLoaded", function () {
                      document.querySelectorAll('button[data-bs-toggle="collapse"]').forEach(button => {
                      
                          button.addEventListener("click", event => {
                              if (button.getAttribute("aria-expanded") === "false") {
                                  button.innerHTML = '<i class="fa fa-caret-square-down"></i>&nbsp;{{JsEncode(showText)}}';
                              } else {
                                  button.innerHTML = '<i class="fa fa-caret-square-up"></i>&nbsp;{{JsEncode(hideText)}}';
                              }
                          });
                      });
                  });
                  """;
    }

    /// <summary>
    /// Gets the script that scrolls to an element (without the smooth scrolling) when the page is loaded.
    /// </summary>
    /// <param name="anchor">
    /// The id of the element.
    /// </param>
    /// <returns>
    /// The script.
    /// </returns>
    public static string LoadGotoAnchor(string anchor)
    {
        return $$"""
                  document.addEventListener('DOMContentLoaded', function () {
                      let htmlElement = document.querySelector("html");
                      htmlElement.style.scrollBehavior = "auto";
                  
                      document.getElementById('{{anchor}}').scrollIntoView();
                  
                      htmlElement.style.scrollBehavior = 'smooth';
                  });
                  """;
    }

    /// <summary>
    /// Gets the script of the reaction buttons: <c>setReaction</c> sends the reaction and replaces the reactions box with the answer of the api
    ///   (the tooltips of the replaced box are removed, the ones of the new box created; they are not animated,
    ///   a hide animation would end after the tooltip is removed)
    /// </summary>
    /// <returns>
    /// The script.
    /// </returns>
    // a method like the other script blocks
#pragma warning disable S3400
    public static string SetReactionJs()
#pragma warning restore S3400
    {
        return """
               function reactionTooltips(box) {
                   return box.querySelectorAll('[data-bs-toggle="tooltip"]');
               }

               function setReaction(messageId, reaction) {
                   fetch("/api/Reaction/React/" + messageId + "/" + reaction,
                           {
                               method: "POST",
                               headers: {
                                   "Accept": "application/json",
                                   "Content-Type": "application/json;charset=utf-8",
                                   "RequestVerificationToken": document.querySelector('input[name="__RequestVerificationToken"]').value
                               }
                           }).then(res => res.json())
                       .then(response => {
                           const box = document.getElementById("dvReactions" + response.messageID);

                           reactionTooltips(box).forEach(el => bootstrap.Tooltip.getInstance(el)?.dispose());

                           box.outerHTML = response.reactionsHtml;

                           reactionTooltips(document.getElementById("dvReactions" + response.messageID))
                               .forEach(el => bootstrap.Tooltip.getOrCreateInstance(el));
                       }).catch(function (error) {
                           errorLog(error);
                       });
               }
               """;
    }

    /// <summary>
    /// Creates the script of the BBCode editor (<c>yafEditor</c>) with the localized texts of its dialogs, and the
    /// <c>setStyle</c> and <c>insertAttachment</c> functions of the toolbar.
    /// </summary>
    /// <param name="editorId">The id of the textarea.</param>
    /// <param name="urlTitle">The title of the link dialog.</param>
    /// <param name="urlDescription">The description of the link dialog.</param>
    /// <param name="urlImageTitle">The title of the image dialog.</param>
    /// <param name="urlImageDescription">The description of the image dialog.</param>
    /// <param name="description">The label of the description field.</param>
    /// <param name="mediaTitle">The title of the media dialog.</param>
    /// <param name="insertNote">The title of the note dialog.</param>
    /// <param name="typeTitle">The label of the note type.</param>
    /// <returns>The script.</returns>
    public static string CreateEditorJs(
            string editorId,
            string urlTitle,
            string urlDescription,
            string urlImageTitle,
            string urlImageDescription,
            string description,
            string mediaTitle,
            string insertNote,
            string typeTitle)
    {
        return $$"""
                  (function () {
                      const createEditor = function () {
                          window.{{editorId}}=new yafEditor("{{editorId}}", "{{JsEncode(urlTitle)}}", "{{JsEncode(urlDescription)}}", "{{JsEncode(urlImageTitle)}}", "{{JsEncode(urlImageDescription)}}", "{{JsEncode(description)}}",
                                                           "{{JsEncode(mediaTitle)}}", "{{JsEncode(insertNote)}}", "{{JsEncode(typeTitle)}}");
                      };

                      /* the script of an editor that is loaded after the page (the signature tab of the admin edit user page) runs after DOMContentLoaded; a block comment, the admin page puts the script in one line */
                      if (document.readyState === "loading") {
                          document.addEventListener("DOMContentLoaded", createEditor);
                      } else {
                          createEditor();
                      }
                  })();
                                    function setStyle(style,option) {
                                             {{editorId}}.FormatText(style,option);
                                    }
                                    function insertAttachment(id,url) {
                                        {{editorId}}.FormatText("attach", id);
                                        
                                        var modal = bootstrap.Modal.getInstance(document.getElementById('UploadDialog'));
                  
                                        /* a fast upload ends while the dialog is still opening (bootstrap ignores hide() then); a block comment, because the admin edit user page puts the editor script in one line */
                                        if (modal && modal._isShown && modal._isTransitioning) {
                                            document.getElementById('UploadDialog').addEventListener('shown.bs.modal', () => modal.hide(), { once: true });
                                        } else if (modal && modal._isShown) {
                                            modal.hide();
                                        }
                                    }
                  
                  """;
    }

    /// <summary>
    /// Creates the script that turns the textarea into the SCEditor WYSIWYG editor, and the <c>setStyle</c> and
    /// <c>insertAttachment</c> functions.
    /// </summary>
    /// <param name="editorId">The id of the textarea.</param>
    /// <param name="maxLength">The maximum number of characters (0 for no limit).</param>
    /// <param name="locale">The language of the editor.</param>
    /// <param name="toolbar">The buttons of the toolbar.</param>
    /// <param name="styles">The style sheets of the editor content (quoted, comma separated).</param>
    /// <param name="extensionsUrl">The url of the custom BB codes.</param>
    /// <param name="dragDropJs">The options of the drag and drop upload (see <see cref="SCEditorDragDropJs"/>), or empty.</param>
    /// <returns>The script.</returns>
    public static string CreateSCEditorJs(
        string editorId,
        int maxLength,
        string locale,
        string toolbar,
        string styles,
        string extensionsUrl,
        string dragDropJs)
    {
        return $$$"""
                     var textarea = document.getElementById('{{{editorId}}}');
                     
                     const noAttachmentsText = '{{{HttpUtility.HtmlEncode(BoardContext.Current.Get<ILocalization>().GetText("ATTACHMENTS", "NO_ATTACHMENTS"))}}}';

                     sceditor.create(textarea, {
                         autoUpdate: true,
                         autoExpand: true,
                         maxLength: {{{(maxLength > 0 ? maxLength.ToString() : "null")}}},
                         locale: '{{{locale}}}',
                         toolbar: '{{{toolbar}}}',
                         root: '',
                         plugins: 'plaintext,dragdrop,undo,mentions,alternative-lists,markdowninsert,attachpreview',
                         styles: [{{{styles}}}],
                         extensionsUrl: '{{{extensionsUrl}}}',
                         albumsPreviewUrl: '/api/Albums/GetImagePreview?imageId=',
                         attachmentsPreviewUrl: '/api/Attachment/GetEditorPreviews?ids=',
                         mentionsUrl: '/api/User/GetMentionUsers?users={q}'
                         {{{dragDropJs}}}
                     });
                     
                     function setStyle(style, option) {
                         sceditor.instance(textarea).insert(`[${style}]${option}[/${style}]`);
                     }
                     function insertAttachment(id, url) {
                         sceditor.instance(textarea).insert(`[attach]${id}[/attach]`);
                         
                         var modal = bootstrap.Modal.getInstance(document.getElementById('UploadDialog'));
                         
                         /* a fast upload ends while the dialog is still opening (bootstrap ignores hide() then); a block comment, because the admin edit user page puts the editor script in one line */
                         if (modal && modal._isShown && modal._isTransitioning) {
                             document.getElementById('UploadDialog').addEventListener('shown.bs.modal', () => modal.hide(), { once: true });
                         } else if (modal && modal._isShown) {
                             modal.hide();
                         }
                     }
                    
                     """;
    }

    /// <summary>
    /// Gets the <c>dragdrop</c> option of the SCEditor: a dropped or pasted file is uploaded and inserted as attachment.
    /// </summary>
    /// <param name="fileUploaderUrl">The file uploader URL.</param>
    /// <returns>The option (starts with a comma).</returns>
    public static string SCEditorDragDropJs(string fileUploaderUrl)
    {
        return $$"""
                         	 ,dragdrop: {
                         	 handlePaste: true,
                         	 handleFile: function (file, createPlaceholder) {
                 var placeholder = createPlaceholder();

                 const url = "{{fileUploaderUrl}}";

                 const formData = new FormData();
                          
                 formData.append('file', file);

                 // the upload action validates the antiforgery token of the page
                 const token = document.querySelector('input[name="__RequestVerificationToken"]');

                 fetch(url, {
                     method: "POST",
                     body: formData,
                     headers: token ? { "RequestVerificationToken": token.value } : {}
                  }).then(response => response.json()).then(data => {
                  if (data.length) {
                     if (data[0].error) {
                         const _ = new Notify({
                                 title: "{{NotifyTitle()}}",
                                 message: data[0].error,
                                 icon: "fa fa-exclamation-triangle"
                             },
                             {
                                 type: "danger",
                                 element: "body",
                                 position: null,
                                 placement: { from: "top", align: "center" },
                                 delay: {{BoardContext.Current.BoardSettings.MessageNotifcationDuration}} * 1000
                             });
                          
                         placeholder.cancel();
                     } else {
                         insertAttachment(data[0].fileID, data[0].fileID);
                         placeholder.cancel();
                     }
                 } else {
                     console.error("error");
                     placeholder.cancel();
                 }
                 }).catch(error => {
                 console.error("error: ", error);
                 placeholder.cancel();
                 });
                 }
                 }
                 """;
    }

    /// <summary>
    /// Gets the script that uploads the files dropped on the BBCode editor and inserts them as attachments.
    /// </summary>
    /// <param name="fileUploaderUrl">
    /// The file uploader URL.
    /// </param>
    /// <param name="editorHolderCssClass">The CSS class of the element that accepts the files.</param>
    /// <returns>
    /// The script.
    /// </returns>
    public static string FileAutoUploadLoadJs(
        string fileUploaderUrl, string editorHolderCssClass)
    {
        return $$"""
                 (function () {
                     "use strict";
                     /* only drags with files are handled: a dragged text is dropped as usual (it was blocked and showed "No File") */
                     const hasFiles = e => !!e.dataTransfer && Array.from(e.dataTransfer.types).includes("Files");

                     document.addEventListener("DOMContentLoaded",
                         function() {
                             const dropZone = document.querySelector(".{{editorHolderCssClass}}");

                             if (!dropZone) return;

                             ["dragenter", "dragover"].forEach(event => {
                                 dropZone.addEventListener(event, e => {
                                     if (hasFiles(e)) {
                                         e.preventDefault();
                                     }
                                 });
                             });

                             dropZone.addEventListener("drop", e => {
                                 if (hasFiles(e)) {
                                     e.preventDefault();
                                     e.stopPropagation();
                                     filesUpload(e.dataTransfer.files);
                                 }
                             });

                             /* a file dropped next to the editor does not open the file instead of the page */
                             ["dragover", "drop"].forEach(event => {
                                 document.body.addEventListener(event, e => {
                                     if (hasFiles(e)) {
                                         e.preventDefault();
                                     }
                                 });
                             });
                         });

                     /* each file is uploaded on its own (the upload takes one file, several files sent as "files" were not uploaded) */
                     const filesUpload = async files => {
                         for (const file of Array.from(files)) {
                             await fileUpload(file);
                         }
                     };

                     const fileUpload = file => {
                         const formData = new FormData();

                         formData.append("file", file);

                         /* the upload action validates the antiforgery token of the page */
                         const token = document.querySelector('input[name="__RequestVerificationToken"]');

                         return fetch("{{fileUploaderUrl}}", {
                             method: "POST",
                             body: formData,
                             headers: token ? { "RequestVerificationToken": token.value } : {}
                         })
                             .then(response => response.json())
                             .then(data => {
                                 if (data.length) {
                                     if (data[0].error) {
                                         const _ = new Notify({
                                                 title: "{{NotifyTitle()}}",
                                                 message: data[0].error,
                                                 icon: "fa fa-exclamation-triangle"
                                             },
                                             {
                                                 type: "danger",
                                                 element: "body",
                                                 position: null,
                                                 placement: { from: "top", align: "center" },
                                                 delay: {{BoardContext.Current.BoardSettings.MessageNotifcationDuration}} * 1000
                                             });

                                     } else {
                                         insertAttachment(data[0].fileID, data[0].fileID);
                                     }
                                 } else {
                                     console.error("error");
                                 }
                             })
                             .catch(error => {
                                 console.error("error: ", error);
                             });
                     };
                 })();
                 """;
    }

    /// <summary>
    /// Gets the script of the upload dialog: the drop area and the file input upload the files (<c>FileUploader</c>).
    /// </summary>
    /// <param name="fileUploaderUrl">
    /// The file uploader URL.
    /// </param>
    /// <returns>
    /// The script.
    /// </returns>
    public static string FileUploadLoadJs(
        string fileUploaderUrl)
    {
        return $$"""
                 document.addEventListener("DOMContentLoaded", function() {
                     const fileUploader = new FileUploader({
                         dropZone: "drop-area",
                         url: "{{fileUploaderUrl}}",
                         fileInput: ".fileinput-button",
                         errorTitle: "{{NotifyTitle()}}",
                         errorDelay: {{BoardContext.Current.BoardSettings.MessageNotifcationDuration}}
                     });
                 });

                 """;
    }

    /// <summary>
    /// Gets the script of the topic select: a Choices.js select with the topics of the selected forum (searched and
    /// loaded page by page), the selected topic is stored in a hidden field.
    /// </summary>
    /// <param name="topicDropDownId">
    /// The topic drop down Id.
    /// </param>
    /// <param name="topicHiddenId">
    /// the selected topic Id hidden field
    /// </param>
    /// <param name="forumDropDownId">
    /// The forum drop down identifier.
    /// </param>
    /// <param name="placeHolder">
    /// The select placeholder.
    /// </param>
    /// <returns>
    /// The script.
    /// </returns>
    public static string SelectTopicsLoadJs(
        string topicDropDownId,
        string topicHiddenId,
        string forumDropDownId,
        string placeHolder)
    {
        return $$"""
                 var topicsSelect = new Choices("#{{topicDropDownId}}", {
                     allowHTML: false,
                     shouldSort: false,
                     classNames: { containerOuter: ['choices', 'w-100'] },
                     placeholderValue: "{{JsEncode(placeHolder)}}",
                     resetScrollPosition: false
                 });
                 
                 var forumsSelectValue = document.getElementById('{{forumDropDownId}}');
                 
                 var query = {
                     ForumId: forumsSelectValue.value,
                     TopicId: {{BoardContext.Current.PageTopicID}},
                     PageSize: 0,
                     Page: 0,
                     SearchTerm: ""
                 };
                 topicsSelect.setChoices(function () { return loadChoiceOptions(query, "/api/Topic/GetTopics") });

                 topicsSelect.passedElement.element.addEventListener("choice", function (event) {
                     document.getElementById("{{topicHiddenId}}").value = event.detail.value;
                 });

                 topicsSelect.passedElement.element.addEventListener("search", function (event) {
                 
                     if (event.detail.value.length > 2) {
                         var query = {
                             ForumId: forumsSelectValue.value,
                             TopicId: {{BoardContext.Current.PageTopicID}},
                             PageSize: 15,
                             Page: 0,
                             SearchTerm: event.detail.value
                         };
                         topicsSelect.setChoices(function () { return loadChoiceOptions(query, "/api/Topic/GetTopics") }, "value", "label", true);
                     }
                 });

                 topicsSelect.passedElement.element.addEventListener("showDropdown", function () {
                     var listBox = topicsSelect.choiceList.element;
                     listBox.addEventListener("scroll", function () {
                 
                         const scrollableHeight = listBox.scrollHeight - listBox.clientHeight
                 
                         if (listBox.scrollTop >= scrollableHeight) {
                             const resultsPerPage = 15 * 2,
                                 choices = topicsSelect._store.choices,
                 
                                 lastItem = choices[choices.length - 1],
                 
                                 currentPage = lastItem.customProperties.page,
                 
                                 total = lastItem.customProperties.page == 0
                                     ? topicsSelect._store.choices.length
                                     : resultsPerPage;
                 
                 
                             if (total < lastItem.customProperties.total) {
                                 var query = {
                                     ForumId: document.getElementById('{{forumDropDownId}}').value,
                                     TopicId: {{BoardContext.Current.PageTopicID}},
                                     PageSize: 15,
                                     Page: currentPage + 1,
                                     SearchTerm: ""
                                 };
                 
                                 topicsSelect.setChoices(function () { return loadChoiceOptions(query, "/api/Topic/GetTopics") }, "value", "label", false);
                             }
                         }
                     });
                 });
                 """;
    }

    /// <summary>
    /// Gets the script that loads the topics of the selected forum into the topic select (for <see cref="SelectForumsLoadJs"/>).
    /// </summary>
    /// <returns>The script.</returns>
    public static string LoadTopicsByForumJs()
    {
        return $$"""
             
             topicsSelect.clearChoices();
             
             var query = {
                 ForumId: event.detail.value,
                 TopicId: {{BoardContext.Current.PageTopicID}},
                 PageSize: 0,
                 Page: 0,
                 SearchTerm: ""
             };
             topicsSelect.setChoices(function () { return loadChoiceOptions(query, "/api/Topic/GetTopics") });
             
             """;
    }

    /// <summary>
    /// Gets the script of the forum select: a Choices.js select with the forums (searched and loaded page by page).
    /// </summary>
    /// <param name="forumDropDownId">
    /// The forum drop down identifier.
    /// </param>
    /// <param name="placeHolder">
    /// The placeholder.
    /// </param>
    /// <param name="forumLink">
    /// Whether to go to the forum (or its link) when it is selected.
    /// </param>
    /// <param name="allForumsOption">
    /// Whether to add the option "all forums" (instead of the placeholder).
    /// </param>
    /// <param name="selectedHiddenId">
    /// The id of the hidden field that stores the selected forum, or <c>null</c>.
    /// </param>
    /// <param name="topicsSelectJs">
    /// The script run when a forum is selected (e.g. <see cref="LoadTopicsByForumJs"/>), or <c>null</c>.
    /// </param>
    /// <returns>
    /// The script.
    /// </returns>
    public static string SelectForumsLoadJs(
        string forumDropDownId,
        string placeHolder,
        bool forumLink,
        bool allForumsOption,
        string selectedHiddenId = null,
        string topicsSelectJs = null)
    {
        // forum link
        var forumLinkJs = forumLink
                              ? """
                                forumsSelect.passedElement.element.addEventListener("choice", function (event) {
                                    var json;
                                    
                                    if (event.detail.customProperties) {
                                        try {
                                            json = JSON.parse(event.detail.customProperties);
                                        } catch (e) {
                                            json = event.detail.customProperties;
                                        }
                                
                                        if (json.url !== undefined) {
                                            window.location = json.url;
                                        }
                                    }
                                });
                                """
                              : string.Empty;

        // selected forum id
        var selectHiddenValue = selectedHiddenId.IsSet() ? $"document.getElementById('{selectedHiddenId}').value" : "0";

        var selectHiddenJs = selectedHiddenId.IsSet()
                                 ? $$"""
                                     forumsSelect.passedElement.element.addEventListener("choice", function (event) {
                                         document.getElementById("{{selectedHiddenId}}").value = event.detail.value;
                                         
                                         {{topicsSelectJs}}
                                     });
                                     """
                                 : string.Empty;

        // all forums option
        var allForumsOptionJs = allForumsOption ? "AllForumsOption: true," : string.Empty;

        var placeholderValue = allForumsOption ? string.Empty : $"""placeholderValue: "{JsEncode(placeHolder)}",""";

        return $$"""
                 if (document.getElementById("{{forumDropDownId}}") != null) {
                 var forumsSelect = new window.Choices("#{{forumDropDownId}}", {
                     allowHTML: true,
                     shouldSort: false,
                     classNames: { containerOuter: ['choices', 'w-100', 'choices-forum'] },
                     {{placeholderValue}}
                     resetScrollPosition: false,
                     callbackOnCreateTemplates: createForumSelectTemplates
                 });

                 {{forumLinkJs}}

                 var forumQuery = {
                     {{allForumsOptionJs}}
                     PageSize: 0,
                     Page: 0,
                     SearchTerm: ""
                 };

                 forumsSelect.setChoices(function () {
                 
                     {{selectHiddenJs}}
                     return loadForumChoiceOptions(forumQuery, "/api/Forum/GetForums", {{selectHiddenValue}}) 
                 });

                 forumsSelect.passedElement.element.addEventListener("search", function (event) {
                 
                     if (event.detail.value.length > 2) {
                         var query = {
                             {{allForumsOptionJs}}
                             PageSize: 15,
                             Page: 0,
                             SearchTerm: event.detail.value
                         };
                         forumsSelect.setChoices(function () {
                             return loadForumChoiceOptions(query, "/api/Forum/GetForums", {{selectHiddenValue}}) },
                                 "value", "label", true);
                     }
                 });

                 forumsSelect.passedElement.element.addEventListener("showDropdown", function () {
                     var listBox = forumsSelect.choiceList.element;
                     listBox.addEventListener("scroll", function () {
                 
                         const scrollableHeight = listBox.scrollHeight - listBox.clientHeight
                 
                         if (listBox.scrollTop >= scrollableHeight) {
                             const resultsPerPage = 15 * 2,
                                 choices = forumsSelect._store.choices,
                                 lastItem = choices[choices.length - 1],
                                 currentPage = lastItem.customProperties.page,
                 
                                 total = lastItem.customProperties.page == 0
                                     ? forumsSelect._store.choices.length
                                     : resultsPerPage;
                 
                             if (total < lastItem.customProperties.total) {
                                 var query = {
                                     {{allForumsOptionJs}}
                                     PageSize: 15,
                                     Page: currentPage + 1,
                                     SearchTerm: ""
                                 };
                 
                                 forumsSelect.setChoices(function () {
                                     return loadForumChoiceOptions(query, "/api/Forum/GetForums", {{selectHiddenValue}}) },
                                         "value", "label", false);
                             }
                         }
                     });
                 });
                 }
                 """;
    }

    /// <summary>
    /// Gets the script that shows the strength of the new password and whether the confirmation matches.
    /// </summary>
    /// <param name="passwordClientId">The password client identifier.</param>
    /// <param name="confirmPasswordClientId">The confirm password client identifier.</param>
    /// <param name="minimumChars">The minimum chars.</param>
    /// <param name="notMatchText">The not match text.</param>
    /// <param name="passwordMinText">The password minimum text.</param>
    /// <param name="passwordGoodText">The password good text.</param>
    /// <param name="passwordStrongerText">The password stronger text.</param>
    /// <param name="passwordWeakText">The password weak text.</param>
    /// <returns>Returns the Passwords strength checker JavaScript</returns>
    public static string PasswordStrengthCheckerJs(
        string passwordClientId,
        string confirmPasswordClientId,
        int minimumChars,
        string notMatchText,
        string passwordMinText,
        string passwordGoodText,
        string passwordStrongerText,
        string passwordWeakText)
    {
        // "password" is the name of a JavaScript variable, not a credential
#pragma warning disable S2068
        return $$"""
               document.addEventListener("DOMContentLoaded",
               function() {
                   var password = document.getElementById("{{passwordClientId}}"),
                       passwordConfirm = document.getElementById("{{confirmPasswordClientId}}"),
                       progressBar = document.getElementById("progress-password");
               
                   // "input" also covers pasted and filled in passwords
                   password.addEventListener("input",
                       () => {
                           checkPassword();
                       });
                   passwordConfirm.addEventListener("input",
                       () => {
                           checkPassword();
                       });
               
                   function checkPassword() {
                       const invalid = document.getElementById("PasswordInvalid");
               
                       if (password.value !== "" && passwordConfirm.value !== "" && password.value === passwordConfirm.value) {
                           invalid.style.display = "none";
                           passwordConfirm.setCustomValidity("");
               
                           password.classList.remove("is-invalid");
                           passwordConfirm.classList.remove("is-invalid");
                       } else {
                           invalid.style.display = "block";
                           invalid.innerText = "{{JsEncode(notMatchText)}}";

                           // the form is not sent with different passwords (the classes alone did not stop it)
                           passwordConfirm.setCustomValidity("{{JsEncode(notMatchText)}}");
               
                           // only the confirmation is marked (the password showed "password is required")
                           passwordConfirm.classList.add("is-invalid");
                       }
               
                       const strongRegex = new RegExp("^(?=.{8,})(?=.*[A-Z])(?=.*[a-z])(?=.*[0-9])(?=.*\\W).*$", "g"),
                           mediumRegex =
                               new RegExp(
                                   "^(?=.{7,})(((?=.*[A-Z])(?=.*[a-z]))|((?=.*[A-Z])(?=.*[0-9]))|((?=.*[a-z])(?=.*[0-9]))).*$",
                                   "g"),
                           okRegex = new RegExp("(?=.{{{minimumChars}},}).*", "g");
               
                       document.getElementById("passwordStrength").classList.remove("d-none");
               
                       const passwordHelp = document.getElementById("passwordHelp");
               
                       if (okRegex.test(password.value) === false) {
                           passwordHelp.innerText = "{{JsEncode(passwordMinText)}}";
                           progressBar.className = "progress-bar bg-danger w-25";
                       } else if (strongRegex.test(password.value)) {
                           passwordHelp.innerText = "{{JsEncode(passwordGoodText)}}";
               
                           progressBar.className = "progress-bar bg-success w-100";
                       } else if (mediumRegex.test(password.value)) {
                           passwordHelp.innerText = "{{JsEncode(passwordStrongerText)}}";
                           progressBar.className = "progress-bar bg-warning w-75";
                       } else {
                           passwordHelp.innerText = "{{JsEncode(passwordWeakText)}}";
                           progressBar.className = "progress-bar bg-warning w-50";
                       }
                   }
               
                   const form1 = document.querySelector("form");
               
                   // Validate on submit
                   form1.addEventListener("submit",
                       function(event) {
                           if (form1.checkValidity() === false) {
                               event.preventDefault();
                               event.stopPropagation();
                           }
                           form1.classList.add("was-validated");
                       },
                       false);
               
                   // Validate on input:
                   form1.querySelectorAll(".form-control").forEach(input => {
                       input.addEventListener(("input"),
                           () => {
                               if (input.checkValidity()) {
                                   input.classList.remove("is-invalid");
                                   input.classList.add("is-valid");
                               } else {
                                   input.classList.remove("is-valid");
                                   input.classList.add("is-invalid");
                               }
                           });
                   });
               });
               """;
#pragma warning restore S2068
    }

    /// <summary>
    /// Gets the <c>quickSearch</c> function that opens the search page with the text of the quick search field
    /// (url encoded, so a &amp; or # stays part of the search).
    /// </summary>
    /// <param name="url">
    /// The url of the search page.
    /// </param>
    /// <returns>
    /// The script.
    /// </returns>
    public static string DoQuickSearchJs(string url)
    {
        return $$"""
                  function quickSearch() {
                      var searchInput = document.getElementById("QuickSearch").value;
                  
                      if (searchInput.length) {
                          var url = "{{JsEncode(url)}}";
                  
                          window.location.replace(url + "?search=" + encodeURIComponent(searchInput));
                      }
                  }
                  """;
    }

    /// <summary>
    /// Gets the script that adds the popover with the icon legend to the forum or topic icons.
    /// </summary>
    /// <param name="content">
    /// The HTML of the legend (inserted as is into a quoted JavaScript string).
    /// </param>
    /// <param name="cssClass">
    /// The CSS class of the icons.
    /// </param>
    /// <returns>
    /// The script
    /// </returns>
    public static string ForumIconLegendPopoverJs(string content, string cssClass)
    {
        return $$"""
                 var popoverTriggerIconList = [].slice.call(document.querySelectorAll('.{{cssClass}}'));
                                       var popoverIconList = popoverTriggerIconList.map(function(popoverTriggerEl) {
                                            return new bootstrap.Popover(popoverTriggerEl,{
                                            html: true,
                                            content: "{{content}}",
                                            trigger: "focus"
                                            });
                                     });
                 """;
    }

    /// <summary>
    /// Gets the script that adds the user info hover card to the user links (<c>.hc-user</c>).
    /// </summary>
    /// <returns>
    /// The script.
    /// </returns>
    public static string HoverCardJs()
    {
        return $$"""
                 document.addEventListener('DOMContentLoaded', function() {
                     document.querySelectorAll(".hc-user").forEach(pop => {
                 	    userCardContent(pop, {{BoardContext.Current.BoardSettings.HoverCardOpenDelay}});
                 	});
                 });
                 """;
    }

    /// <summary>
    /// Gets the script of a key event handler that clicks the button when the Enter key is pressed.
    /// </summary>
    /// <param name="buttonClientId">
    /// The id of the button.
    /// </param>
    /// <returns>
    /// The script
    /// </returns>
    public static string ClickOnEnterJs(string buttonClientId)
    {
        return $$$"""
                  if(event.which || event.keyCode){if ((event.which == 13) || (event.keyCode == 13)) {
                                                document.getElementById('{{{buttonClientId}}}').click();return false;}} else {return true};
                  """;
    }

    /// <summary>
    /// Gets the script that opens a confirm dialog when the page is loaded and goes to the link if the user confirms.
    /// </summary>
    /// <param name="title">
    /// The title.
    /// </param>
    /// <param name="text">
    /// The text.
    /// </param>
    /// <param name="yes">
    /// The text of the yes button.
    /// </param>
    /// <param name="no">
    /// The text of the no button.
    /// </param>
    /// <param name="link">
    /// The url opened when the user confirms.
    /// </param>
    /// <returns>
    /// The script
    /// </returns>
    public static string BootBoxConfirmJs(
        string title,
        string text,
        string yes,
        string no,
        string link)
    {
        return $$"""
                  document.addEventListener('DOMContentLoaded', function () {
                      bootbox.confirm({
                          centerVertical: true,
                          title: '{{JsEncode(title)}}',
                          message: '{{JsEncode(text)}}',
                          buttons: {
                              confirm: {
                                  label: '<i class="fa fa-check"></i> ' + '{{JsEncode(yes)}}',
                                  className: "btn-success"
                              },
                              cancel: {
                                  label: '<i class="fa fa-times"></i> ' + '{{JsEncode(no)}}',
                                  className: "btn-danger"
                              }
                          },
                          callback: function (confirmed) {
                              if (confirmed) {
                                  document.location.href = '{{JsEncode(link)}}';
                              }
                          }
                      }
                      );
                  });
                  """;
    }

    /// <summary>
    /// Gets the script that shows a notification.
    /// </summary>
    /// <param name="type">
    /// The type (<c>success</c>, <c>info</c>, <c>warning</c>, <c>danger</c>).
    /// </param>
    /// <param name="body">
    /// The message.
    /// </param>
    /// <returns>
    /// The script.
    /// </returns>
    public static string NotifyJs(string type, string body)
    {
        return $$"""
                 var iconFA = "";
                         var type = "{{JsEncode(type)}}";
                 
                         if (type == "warning") {
                             iconFA = "fa fa-exclamation-triangle";
                         }
                         else if (type == "danger") {
                             iconFA = "fa fa-exclamation-triangle";
                         }
                         else if (type == "info") {
                             iconFA = "fa fa-info-circle";
                         }
                         else if (type == "success") {
                             iconFA = "fa fa-check";
                         }
                 
                         new Notify({
                                 title: "{{NotifyTitle()}}",
                                 message: "{{JsEncode(body)}}",
                                 icon: iconFA
                             },
                             {
                                 type: "{{JsEncode(type)}}",
                                 element: "body",
                                 position: null,
                                 placement: { from: "top", align: "center" },
                                 delay: {{BoardContext.Current.BoardSettings.MessageNotifcationDuration}} * 1000
                             });
                 """;
    }

    /// <summary>
    /// Gets the <c>showModalNotify(type, body, formElement)</c> function that shows a notification (used by the modal dialogs).
    /// </summary>
    /// <returns>
    /// The script.
    /// </returns>
    public static string ModalNotifyJs()
    {
        return $$"""
                 function showModalNotify(type, body, formElement) {var iconFA = "";
                         var type = type;
                 
                         if (type == "warning") {
                             iconFA = "fa fa-exclamation-triangle";
                         }
                         else if (type == "danger") {
                             iconFA = "fa fa-exclamation-triangle";
                         }
                         else if (type == "info") {
                             iconFA = "fa fa-info-circle";
                         }
                         else if (type == "success") {
                             iconFA = "fa fa-check";
                         }
                 
                         new Notify({
                                 title: "{{NotifyTitle()}}",
                                 message: body,
                                 icon: iconFA
                             },
                             {
                                 type: type,
                                 element: formElement,
                                 position: null,
                                 placement: { from: "top", align: "center" },
                                 delay: {{BoardContext.Current.BoardSettings.MessageNotifcationDuration}} * 1000
                             });
                           }
                 """;
    }

    /// <summary>
    /// Gets the script that opens the share topic dialog (a prompt with the link of the topic to copy).
    /// </summary>
    /// <param name="title">
    /// The title.
    /// </param>
    /// <param name="message">
    /// The message.
    /// </param>
    /// <param name="cancel">
    /// The text of the cancel button.
    /// </param>
    /// <param name="ok">
    /// The text of the ok button.
    /// </param>
    /// <param name="value">
    /// The value of the prompt (the link).
    /// </param>
    /// <returns>
    /// The script
    /// </returns>
    public static string BootBoxPromptJs(
        string title,
        string message,
        string cancel,
        string ok,
        string value)
    {
        return $"bootboxShareTopic('{JsEncode(title)}','{JsEncode(message)}','{JsEncode(cancel)}','{JsEncode(ok)}','{JsEncode(value)}');";
    }

    /// <summary>
    /// Gets the script of the user select: a Choices.js select that searches the users, the selected user is stored
    /// in a hidden field.
    /// </summary>
    /// <param name="selectClientId">
    /// The id of the select
    /// </param>
    /// <param name="hiddenUserId">
    /// The hidden id to store the selected user id value
    /// </param>
    /// <param name="placeHolder">
    /// The placeHolder.
    /// </param>
    /// <returns>
    /// The script.
    /// </returns>
    public static string SelectUsersLoadJs(
        string selectClientId,
        string hiddenUserId,
        string placeHolder)
    {
        return $$"""
                 if (document.getElementById("{{selectClientId}}") != null) {

                 var userSelect = new Choices("#{{selectClientId}}", {
                     allowHTML: false,
                     shouldSort: false,
                     classNames: { containerOuter: ['choices', 'w-100'] },
                     placeholderValue: "{{JsEncode(placeHolder)}}",
                     resetScrollPosition: false
                 });

                 var query = {
                     ForumId: 0,
                     TopicId: 0,
                     PageSize: 0,
                     Page: 0,
                     SearchTerm: ""
                 };
                 userSelect.setChoices(function () { return loadChoiceOptions(query, "/api/User/GetUsers") });

                 userSelect.passedElement.element.addEventListener("choice", function (event) {
                     document.getElementById("{{hiddenUserId}}").value = event.detail.value;
                 });

                 userSelect.passedElement.element.addEventListener("search", function (event) {
                     if (event.detail.value.length > 2) {
                         var query = {
                             ForumId: 0,
                             TopicId: 0,
                             PageSize: 15,
                             Page: 0,
                             SearchTerm: event.detail.value
                         };
                         userSelect.setChoices(function () { return loadChoiceOptions(query, "/api/User/GetUsers") }, "value", "label", true);
                     }
                 });

                 userSelect.passedElement.element.addEventListener("showDropdown", function () {
                     var listBox = userSelect.choiceList.element;
                     listBox.addEventListener("scroll", function () {
                 
                         const scrollableHeight = listBox.scrollHeight - listBox.clientHeight
                 
                         if (listBox.scrollTop >= scrollableHeight) {
                             const resultsPerPage = 15 * 2,
                                 choices = userSelect._store.choices,
                 
                                 lastItem = choices[choices.length - 1],
                 
                                 currentPage = lastItem.customProperties.page,
                 
                                 total = lastItem.customProperties.page == 0
                                     ? userSelect._store.choices.length
                                     : resultsPerPage;
                 
                 
                             if (total < lastItem.customProperties.total) {
                                 var query = {
                                     ForumId: 0,
                                     TopicId: 0,
                                     PageSize: 15,
                                     Page: currentPage + 1,
                                     SearchTerm: ""
                                 };
                 
                                 userSelect.setChoices(function () { return loadChoiceOptions(query, "/api/User/GetUsers") }, "value", "label", false);
                             }
                         }
                     });
                 });
                 }
                 """;
    }

    /// <summary>
    /// Gets the <c>LogOutClick</c> function: a confirm dialog that submits the logout form if the user confirms.
    /// </summary>
    /// <param name="title">
    /// The title.
    /// </param>
    /// <param name="text">
    /// The text.
    /// </param>
    /// <param name="yes">
    /// The text of the yes button.
    /// </param>
    /// <param name="no">
    /// The text of the no button.
    /// </param>
    /// <param name="formId">
    /// The id of the logout form (logout is a POST with the antiforgery token, a link could be used by other sites).
    /// </param>
    /// <returns>
    /// Returns the JS String
    /// </returns>
    public static string LogOutJs(
        string title,
        string text,
        string yes,
        string no,
        string formId)
    {
        return $$"""
                 function LogOutClick() {
                                 bootbox.confirm({
                                 centerVertical: true,
                                 title: '{{JsEncode(title)}}',
                                 message: '{{JsEncode(text)}}',
                                 buttons: {
                                     confirm: {
                                         label: '<i class="fa fa-check"></i> ' + '{{JsEncode(yes)}}',
                                         className: "btn-success"
                                     },
                                     cancel: {
                                         label: '<i class="fa fa-times"></i> ' + '{{JsEncode(no)}}',
                                         className: "btn-danger"
                                     }
                                 },
                                 callback: function (confirmed) {
                                     if (confirmed) {
                                         document.getElementById('{{JsEncode(formId)}}').submit();
                                     }
                                 }
                             }
                         );}
                 """;
    }

    /// <summary>
    /// Gets the <c>toggleSelection</c> function of the message history: at most two versions can be selected for the
    /// comparison, a third selection is undone with a warning.
    /// </summary>
    /// <param name="message">
    /// The warning.
    /// </param>
    /// <returns>
    /// The script
    /// </returns>
    public static string ToggleDiffSelectionJs(string message)
    {
        return $$"""
                  function toggleSelection(source) {
                      if (document.querySelectorAll(".form-check-input:checked").length > 2) {
                      source.checked = false;
                      
                      new Notify({
                      title: "{{NotifyTitle()}}",
                      message: '{{JsEncode(message)}}',
                      icon: "fa fa-exclamation-triangle"
                  },
                  {
                      type: 'warning',
                      element: '#diffContent',
                      position: null,
                      placement: { from: "top", align: "center" },
                      delay: {{BoardContext.Current.BoardSettings.MessageNotifcationDuration}} * 1000
                  });
                      
                      }
                  }
                  """;
    }

    /// <summary>
    /// Gets the <c>dialogFunctions(event)</c> function that runs a script when a modal dialog is loaded.
    /// </summary>
    /// <param name="functionsJs">The script to run.</param>
    /// <returns>The script.</returns>
    public static string DialogFunctionsJs(string functionsJs)
    {
        return $$"""
                 function dialogFunctions(event) {
                     {{functionsJs}}
                 }
                 """;
    }

    /// <summary>
    /// A script for the edit role page (not used by the pages): when it is saved, the access mask of every forum is
    /// sent to the api.
    /// </summary>
    /// <returns>
    /// The script
    /// </returns>
    public const string SetGroupMaskJs = """
                                         document.getElementById("Save").addEventListener("click", (e) => {
                                           
                                             document.querySelectorAll(".accessMasks").forEach(mask => {
                                                 var roleId = document.getElementById("Input_Id").value;
                                         
                                                 if (roleId) {
                                                     const forumId = mask.parentNode.querySelector("input[type='hidden']").value,
                                                         accessMaskId = mask.parentNode.querySelector("select option:checked").value,
                                                         data = {};
                                         
                                                     data.UserId = forumId;
                                                     data.PageSize = accessMaskId;
                                                     data.PageNumber = roleId;
                                         
                                                     const ajaxUrl = "/api/AccessMask/SetGroupMask";
                                         
                                                     // the form is submitted at the same time, keepalive finishes the request
                                                     // when the page is left (otherwise the browser cancels it)
                                                     fetch(ajaxUrl,
                                                         {
                                                             method: "POST",
                                                             keepalive: true,
                                                             body: JSON.stringify(data),
                                                             headers: {
                                                                 'Accept': "application/json",
                                                                 'Content-Type': "application/json;charset=utf-8",
                                                                 'RequestVerificationToken': document
                                                                     .querySelector('input[name="__RequestVerificationToken"]').value
                                                             }
                                                         });
                                                 }
                                             });
                                         });
                                         """;

    /// <summary>
    /// The <c>addConsentCookie(name, value, days)</c> function of the cookie consent.
    /// </summary>
    /// <returns>
    /// The script.
    /// </returns>
    public const string CookieConsentJs = """
                                          function addConsentCookie(name, value, days) {
                                                  var expires;
                                          
                                                  if (days) {
                                                      var date = new Date();
                                                      date.setTime(date.getTime() + (days * 24 * 60 * 60 * 1000));
                                                      expires = "; expires=" + date.toGMTString();
                                                  } else {
                                                      expires = "";
                                                  }
                                                  document.cookie = encodeURIComponent(name) + "=" + encodeURIComponent(value) + expires + "; path=/";
                                              }
                                          """;

    /// <summary>
    /// Select load js (the texts of the options are text, e.g. group or access mask names, not html).
    /// </summary>
    public const string ChoicesLoadJs = """
                                         if (document.querySelector(".select2-select") != null) {
                                         const choice = new window.Choices(document.querySelector(".select2-select"), {
                                            allowHTML: false,
                                            shouldSort: false,
                                            placeholderValue: document.querySelector(".select2-select").getAttribute("placeholder"),
                                            classNames: {
                                                containerOuter: ['choices', 'w-100']
                                            }
                                        });
                                        }
                                        """;

    /// <summary>
    /// The script that validates the forms with the class <c>needs-validation</c> before they are submitted.
    /// </summary>
    /// <returns>
    /// Returns the JS String
    /// </returns>
    public const string FormValidatorJs = """
                                          document.querySelectorAll(".needs-validation").forEach(form => {
                                              form.addEventListener("submit", function (event) {
                                                  // buttons with formnovalidate (e.g. register, resend the verification mail) don't need the fields
                                                  if (!(event.submitter && event.submitter.hasAttribute("formnovalidate")) && !form.checkValidity()) {
                                                      event.preventDefault();
                                                      event.stopPropagation();
                                                  }
                                          
                                                  form.classList.add("was-validated");
                                              }, false);
                                          });
                                          """;

    /// <summary>
    /// The script that creates the Bootstrap tooltips of the page (only if <c>tooltipTriggerList</c> is defined).
    /// </summary>
    /// <returns>The script.</returns>
    public const string ToolTipJs = """
                                    if (typeof tooltipTriggerList !== 'undefined') {const tooltipTriggerList = document.querySelectorAll('[data-bs-toggle="tooltip"]')
                                                     const tooltipList = [...tooltipTriggerList].map(tooltipTriggerEl => new bootstrap.Tooltip(tooltipTriggerEl))  }
                                    """;

    /// <summary>
    /// The title of the notifications (the name of the board): the notify script shows it as html.
    /// </summary>
    /// <returns>The encoded title for a quoted JavaScript string.</returns>
    private static string NotifyTitle()
    {
        return JsEncode(HttpUtility.HtmlEncode(BoardContext.Current.BoardSettings.Name));
    }

    /// <summary>
    /// Encodes a text (translations, names, messages) for a quoted JavaScript string,
    /// quotes, line breaks and html characters are escaped.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The encoded value.</returns>
    private static string JsEncode(string value)
    {
        return HttpUtility.JavaScriptStringEncode(value ?? string.Empty);
    }
}