// Для головної сторінки
if (document.getElementById('categories-container')) {
    loadCategories();
    loadMenuItems();
}

// Для адмін-панелі
if (document.getElementById('admin-menu-container')) {
    loadAdminMenuItems();
}

// Для сторінки додавання страви
if (document.getElementById('categorySelect') && window.location.pathname.includes('add-item')) {
    loadCategoriesForSelect();
}

// Для сторінки редагування
if (document.getElementById('categorySelect') && window.location.pathname.includes('edit-item')) {
    loadCategoriesForSelect();
    loadItemForEdit();
}

async function loadCategories() {
    const response = await fetch('/api/categories');
    const categories = await response.json();

    const container = document.getElementById('categories-container');
    container.innerHTML = categories.map(c => `
        <div class="category-card">
            <img src="${c.imageUrl}" alt="${c.name}">
            <h3>${c.name}</h3>
            <p>${c.description}</p>
        </div>
    `).join('');
}

async function loadMenuItems() {
    const response = await fetch('/api/menu-items');
    const menuItems = await response.json();

    const container = document.getElementById('menu-container');
    container.innerHTML = menuItems.map(m => `
        <div class="menu-card">
            <img src="${m.imageUrl}" alt="${m.name}">
            <div class="menu-card-content">
                <h3>${m.name}</h3>
                <p>${m.description}</p>
                <div class="price">${m.price} ₴</div>
            </div>
        </div>
    `).join('');
}

async function loadAdminMenuItems() {
    const response = await fetch('/api/admin/menu-items');
    const menuItems = await response.json();

    const container = document.getElementById('admin-menu-container');
    container.innerHTML = menuItems.map(m => `
        <div class="menu-card">
            <img src="${m.imageUrl}" alt="${m.name}">
            <div class="menu-card-content">
                <h3>${m.name}</h3>
                <p>${m.description}</p>
                <div class="price">${m.price} ₴</div>
                <div class="admin-actions">
                    <button class="btn-edit" onclick="location.href='/admin/edit-item/${m.id}'">Редагувати</button>
                    <form method="post" action="/admin/delete-item/${m.id}" style="display: inline;">
                        <button type="submit" class="btn-delete" onclick="return confirm('Видалити цю страву?')">Видалити</button>
                    </form>
                </div>
            </div>
        </div>
    `).join('');
}

async function loadCategoriesForSelect() {
    const response = await fetch('/api/categories');
    const categories = await response.json();

    const select = document.getElementById('categorySelect');
    select.innerHTML = categories.map(c =>
        `<option value="${c.id}">${c.name}</option>`
    ).join('');
}

async function loadItemForEdit() {
    const id = window.location.pathname.split('/').pop();
    const response = await fetch(`/api/menu-items/${id}`);
    const item = await response.json();

    document.getElementById('itemId').value = item.id;
    document.getElementById('itemName').value = item.name;
    document.getElementById('itemDescription').value = item.description;
    document.getElementById('itemPrice').value = item.price;
    document.getElementById('itemImageUrl').value = item.imageUrl;
    document.getElementById('categorySelect').value = item.categoryId;

    document.getElementById('editForm').action = `/admin/edit-item/${id}`;
}