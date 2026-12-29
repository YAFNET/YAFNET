function getSearchResultsData(pageNumber) {
    var searchInput = document.querySelector('.searchInput').value,
        searchInputUser = document.querySelector('.searchUserInput').value,
        searchInputTag = document.querySelector('.searchTagInput').value,
        placeHolder = document.getElementById('SearchResultsPlaceholder'),
        ajaxUrl = placeHolder.dataset.url + 'api/Search/GetSearchResults',
        loadModal = new bootstrap.Modal('#loadModal');

    var useDisplayName = document.querySelector('.searchUserInput').dataset.display === 'True';

    // filter options
    var pageSize = document.querySelector('.resultsPage').value,
        titleOnly = document.querySelector('.titleOnly').value,
        searchWhat = document.querySelector('.searchWhat').value;

    var minimumLength = placeHolder.dataset.minimum;

    // Forum Filter
    var searchForum = document.querySelector('.searchForum').value === ''
        ? 0
        : parseInt(document.querySelector('.searchForum').value);

    var searchText = '';

    if (searchInput.length && searchInput.length >= minimumLength ||
        searchInputUser.length && searchInputUser.length >= minimumLength ||
        searchInputTag.length && searchInputTag.length >= minimumLength) {

        var replace;

        if (searchInput.length && searchInput.length >= minimumLength) {
            if (titleOnly === '1') {
                // ADD Topic Filter
                if (searchWhat === '0') {
                    // Match all words
                    replace = searchInput;
                    searchText += ` Topic: (${replace.replace(/(^|\s+)/g, '$1+')})`;
                } else if (searchWhat === '1') {
                    // Match Any Word
                    searchText += ` Topic: ${searchInput}`;
                } else if (searchWhat === '2') {
                    // Match Exact Phrase
                    searchText += ` Topic:"${searchInput}"`;
                }
            } else {
                if (searchWhat === '0') {
                    // Match all words
                    replace = searchInput;
                    searchText += `(${replace.replace(/(^|\s+)/g, '$1+')})`;
                } else if (searchWhat === '1') {
                    // Match Any Word
                    searchText += `${searchInput}`;
                } else if (searchWhat === '2') {
                    // Match Exact Phrase
                    searchText += `"${searchInput}"`;
                }
            }
        }

        if (searchInputUser.length && searchInputUser.length >= minimumLength) {
            var author = useDisplayName ? 'AuthorDisplay' : 'Author';

            searchText = addSearchFilter(searchText, author, searchInputUser);
        }

        if (searchInputTag.length && searchInputTag.length >= minimumLength) {
            searchText = addSearchFilter(searchText, 'TopicTags', searchInputTag);
        }

        var searchTopic = {};
        searchTopic.ForumId = searchForum;
        searchTopic.PageSize = pageSize;
        searchTopic.Page = pageNumber;
        searchTopic.SearchTerm = searchText;

        empty(placeHolder);

        // show loading screen 
        loadModal.show();

        fetch(ajaxUrl,
            {
                method: 'POST',
                body: JSON.stringify(searchTopic),
                headers: {
                    Accept: 'application/json',
                    "Content-Type": 'application/json;charset=utf-8'
                }
            }).then(res => res.json()).then(data => {
            document.getElementById('loadModal').addEventListener('shown.bs.modal',
                () => {
                    loadModal.hide();
                });

            var posted = placeHolder.dataset.posted,
                by = placeHolder.dataset.by,
                lastPost = placeHolder.dataset.lastpost,
                topic = placeHolder.dataset.topic;

            if (data.SearchResults.length === 0) {
                loadModal.hide();

                const noText = placeHolder.dataset.notext;

                const div = document.createElement('div');

                div.innerHTML = `<div class="alert alert-warning text-center mt-3" role="alert">${noText}</div>`;

                placeHolder.appendChild(div);

                empty(document.getElementById('SearchResultsPagerTop'));
                empty(document.getElementById('SearchResultsPagerBottom'));

            } else {
                loadModal.hide();

                data.SearchResults.forEach((dataItem) => {
                    var item = document.createElement('div');

                    var tags = ' ';

                    if (dataItem.TopicTags) {
                        const topicTags = dataItem.TopicTags.split(',');

                        topicTags.forEach((d) => {
                            tags += `<span class='badge text-bg-secondary me-1'><i class='fas fa-tag ms-1'></i>${d
                                }</span>`;
                        });
                    }

                    item.innerHTML =
                        `<div class="row"><div class="col"><div class="card border-0 w-100 mb-3"><div class="card-header bg-transparent border-top border-bottom-0 px-0 pb-0 pt-4 topicTitle"><h5> <a title="${
                        topic}" href="${dataItem.TopicUrl}">${dataItem.Topic}</a>&nbsp;<a title="${lastPost}" href="${
                        dataItem.MessageUrl
                        }"><i class="fas fa-external-link-alt"></i></a> <small class="text-body-secondary">(<a href="${
                        dataItem.ForumUrl}">${dataItem.ForumName
                        }</a>)</small></h5></div><div class="card-body px-0"><h6 class="card-subtitle mb-2 text-body-secondary">${
                        dataItem.Description
                        }</h6><div class="card-text messageContent">${dataItem.Message
                        }</div></div><div class="card-footer bg-transparent border-top-0 px-0 py-2"> <small class="text-body-secondary"><span class="fa-stack"><i class="fa fa-calendar-day fa-stack-1x text-secondary"></i><i class="fa fa-clock fa-badge text-secondary"></i> </span>${
                        posted} ${dataItem.Posted} <i class="fa fa-user text-secondary"></i>${by} ${useDisplayName
                        ? dataItem.UserDisplayName
                        : dataItem.UserName}${tags}</small> </div></div></div></div>`;

                    placeHolder.appendChild(item);
                });

                highlightCodeResults(placeHolder);

                setSearchPageNumber(pageSize, pageNumber, data.TotalRecords);

                // Gallery
                for (const el of document.querySelectorAll('[data-toggle="lightbox"]')) {
                    const lightBox = window.bootstrap.Lightbox;
                    el.addEventListener('click', lightBox.initialize);
                }
            }
        }).catch(function(error) {
            console.log(error);

            // the loading dialog is closed (also while it is still opening) and the error is shown in the
            // results, the next search shows its results again
            document.getElementById('loadModal').addEventListener('shown.bs.modal', () => loadModal.hide(), { once: true });
            loadModal.hide();

            empty(document.getElementById('SearchResultsPagerTop'));
            empty(document.getElementById('SearchResultsPagerBottom'));

            placeHolder.textContent = error;
        });
    }
}

// adds a required filter (user name or tag) to the search: the value is searched as phrase (a name can
// contain spaces), the filter is combined with the other search terms and filters
function addSearchFilter(searchText, field, value) {
    const filter = `${field}:"${value.replace(/["\\]/g, '')}"`;

    return searchText.length ? `${searchText} AND ${filter}` : `+${filter}`;
}

// highlights the code blocks of the results and marks the found words in them again (the highlighter only gets the text)
function highlightCodeResults(placeHolder) {
    const blocks = [...placeHolder.querySelectorAll('pre > code')].map(code => ({
        code, words: new Set([...code.querySelectorAll('mark')].map(mark => mark.textContent))
    }));

    Prism.highlightAllUnder(placeHolder);

    blocks.filter(block => block.words.size > 0).forEach(({ code, words }) => {
        const texts = [];
        const walker = document.createTreeWalker(code, NodeFilter.SHOW_TEXT);

        while (walker.nextNode()) {
            texts.push(walker.currentNode);
        }

        texts.forEach(text => {
            // the words and the text between them
            const parts = text.data.split(/([\p{L}\p{N}_]+)/u);

            if (!parts.some(part => words.has(part))) {
                return;
            }

            text.replaceWith(...parts.map(part => {
                if (!words.has(part)) {
                    return part;
                }

                const mark = document.createElement('mark');

                mark.textContent = part;

                return mark;
            }));
        });
    });
}

function setSearchPageNumber(pageSize, pageNumber, total) {
    const pages = Math.ceil(total / pageSize),
        pagerHolderTop = document.getElementById('SearchResultsPagerTop'),
        pagerHolderBottom = document.getElementById('SearchResultsPagerBottom'),
        pagination = document.createElement('ul'),
        paginationNavTop = document.createElement('nav'),
        paginationNavBottom = document.createElement('nav');

    paginationNavTop.setAttribute('aria-label', 'Search Page Results');
    paginationNavBottom.setAttribute('aria-label', 'Search Page Results');

    pagination.classList.add('pagination');

    empty(pagerHolderTop);
    empty(pagerHolderBottom);

    if (pageNumber > 0) {
        const page = document.createElement('li');

        page.classList.add('page-item');

        page.innerHTML =
            `<a href="javascript:getSearchResultsData(${pageNumber - 1
            })" class="page-link"><i class="fas fas fa-angle-left" aria-hidden="true"></i></a>`;

        pagination.appendChild(page);
    }

    var start = pageNumber - 2;
    var end = pageNumber + 3;

    if (start < 0) {
        start = 0;
    }

    if (end > pages) {
        end = pages;
    }

    if (start > 0) {
        let page = document.createElement('li');

        page.classList.add('page-item');
        page.innerHTML = `<a href="javascript:getSearchResultsData(${0});" class="page-link">1</a>`;

        pagination.appendChild(page);

        page = document.createElement('li');

        page.classList.add('page-item');
        page.classList.add('disabled');

        page.innerHTML = '<a class="page-link" href="#" tabindex="-1">...</a>';

        pagination.appendChild(page);
    }

    for (var i = start; i < end; i++) {
        if (i === pageNumber) {
            const page = document.createElement('li');

            page.classList.add('page-item');
            page.classList.add('active');

            page.innerHTML = `<span class="page-link">${i + 1}</span>`;

            pagination.appendChild(page);
        } else {
            const page = document.createElement('li');

            page.classList.add('page-item');
            page.innerHTML = `<a href="javascript:getSearchResultsData(${i});" class="page-link">${i + 1}</a>`;

            pagination.appendChild(page);
        }
    }

    if (end < pages) {
        let page = document.createElement('li');

        page.classList.add('page-item');
        page.classList.add('disabled');
        page.innerHTML = '<a class="page-link" href="#" tabindex="-1">...</a>';

        pagination.appendChild(page);

        page = document.createElement('li');

        page.classList.add('page-item');
        page.innerHTML = `<a href="javascript:getSearchResultsData(${pages - 1})" class="page-link">${pages}</a>`;

        pagination.appendChild(page);
    }

    if (pageNumber < pages - 1) {
        const page = document.createElement('li');

        page.classList.add('page-item');
        page.innerHTML =
            `<a href="javascript:getSearchResultsData(${pageNumber + 1
            })" class="page-link"><i class="fas fas fa-angle-right" aria-hidden="true"></i></a>`;

        pagination.appendChild(page);
    }

    paginationNavTop.appendChild(pagination);

    paginationNavBottom.innerHTML = paginationNavTop.innerHTML;

    pagerHolderTop.appendChild(paginationNavTop);
    pagerHolderBottom.appendChild(paginationNavBottom);
}